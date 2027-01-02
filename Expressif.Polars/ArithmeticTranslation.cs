using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

internal sealed record ArithmeticTranslation(Func<Expr, Expr> Apply, bool Approximate = false, int? Scale = null)
{
    internal static ArithmeticTranslation Bind(LogicalCall call, bool floatingInput, int scale)
    {
        var op = call.Function.CanonicalName;
        var args = call.Arguments;
        if (args.Count == 0)
        {
            return op switch
            {
                "numeric::increment" => Add(1, scale),
                "numeric::decrement" => Add(-1, scale),
                "numeric::oppose" => Multiply(-1, scale),
                "numeric::absolute" => new(value =>
                {
                    using var promoted = value * 1m;
                    return promoted.Abs();
                }),
                "numeric::sign" => new(value =>
                {
                    using var sign = value.Sign();
                    return sign * 1m;
                }, Scale: 0),
                "numeric::invert" => Floating(value =>
                {
                    using var zero = value == 0;
                    using var one = Lit(1d);
                    using var inverse = one / value;
                    return NullWhen(zero, inverse);
                }),
                "numeric::square-power" => Floating(value => value.Pow(2)),
                "numeric::cube-power" => Floating(value => value.Pow(3)),
                "numeric::square-root" => Root(2),
                "numeric::cube-root" => Floating(value => value.Cbrt()),
                _ => throw Unsupported(op),
            };
        }

        if (args[0] is not { IsSpread: false, Parameter.Name: var parameter, Value: LogicalLiteral { Type: "decimal", Value: decimal number } })
            throw Unsupported(op);
        if (parameter == "value" && op is "numeric::add" or "numeric::subtract")
        {
            var times = args switch
            {
                [_, { IsSpread: false, Parameter.Name: "times", IsExplicit: false, Value: null }] => 1,
                [_, { IsSpread: false, Parameter.Name: "times", Value: LogicalLiteral { Type: "decimal", Value: decimal count } }] => Integer(count, op),
                _ => throw Unsupported(op),
            };
            try
            {
                var delta = number * times;
                return Add(op == "numeric::add" ? delta : -delta, scale);
            }
            catch (OverflowException error)
            {
                throw new NotSupportedException($"Literal product for '{op}' exceeds decimal range.", error);
            }
        }

        if (args.Count != 1)
            throw Unsupported(op);
        return (op, parameter) switch
        {
            ("numeric::multiply", "value") => Multiply(number, scale),
            ("numeric::divide", "value") => Divide(number, scale),
            ("numeric::percent-change", "previous") => PercentChange(number, scale),
            ("numeric::power", "exponent") => Floating(value => value.Pow((double)number)),
            ("numeric::nth-root", "exponent") => Root(number),
            ("numeric::greatest-common-divisor" or "numeric::lowest-common-multiple", "value") when !floatingInput
                => CommonFactor.Bind(Integer(number, op), op == "numeric::lowest-common-multiple"),
            _ => throw Unsupported(op),
        };
    }

    private static NotSupportedException Unsupported(string op)
        => new($"Unsupported arithmetic call '{op}', input or literal arguments.");

    private static int Integer(decimal number, string op)
        => number is >= int.MinValue and <= int.MaxValue && decimal.Truncate(number) == number
            ? (int)number : throw Unsupported(op);

    private static ArithmeticTranslation Add(decimal delta, int scale)
        => new(value => value + delta, Scale: Math.Max(delta.Scale, scale));

    private static ArithmeticTranslation Multiply(decimal factor, int scale)
    {
        // Polars uses the larger operand scale for multiplication. Widen the literal
        // to retain the fractional digits of both operands in the product.
        var productScale = Math.Min(28, factor.Scale + scale);
        return new(value =>
        {
            if (factor.Scale == 0 || scale == 0)
                return value * factor;
            using var literal = Lit(factor);
            using var type = DataType.Decimal(38, productScale);
            using var padded = literal.Cast(type);
            return value * padded;
        }, Scale: productScale);
    }

    private static ArithmeticTranslation Floating(Func<Expr, Expr> operation)
        => new(value =>
        {
            using var input = value.Cast<double>();
            return operation(input);
        }, true);

    private static ArithmeticTranslation Divide(decimal divisor, int inputScale)
    {
        if (divisor == 0)
            return new(NullColumn);
        // A reciprocal terminates in base ten only if the reduced denominator
        // has no prime factors other than two and five.
        var denominator = Math.Abs(divisor);
        var scale = 0;
        while (decimal.Truncate(denominator) != denominator)
        {
            denominator *= 10;
            scale++;
        }
        var twos = 0;
        var fives = 0;
        while (denominator % 2 == 0)
        {
            denominator /= 2;
            twos++;
        }
        while (denominator % 5 == 0)
        {
            denominator /= 5;
            fives++;
        }
        return denominator == 1 && Math.Max(twos, fives) <= 28 + scale
            ? Multiply(1m / divisor, inputScale)
            : Floating(value => value / (double)divisor);
    }

    private static ArithmeticTranslation PercentChange(decimal previous, int scale)
    {
        if (previous == 0)
            return new(NullColumn);
        var division = Divide(previous, Math.Max(scale, previous.Scale));
        return new(value =>
        {
            using var difference = value - previous;
            using var ratio = division.Apply(difference);
            return ratio * 100;
        }, division.Approximate, division.Scale);
    }

    private static ArithmeticTranslation Root(decimal degree)
    {
        if (degree == 0)
            return new(NullColumn);
        return Floating(value =>
        {
            using var absolute = value.Abs();
            using var magnitude = absolute.Pow(1d / (double)degree);
            if (degree % 2 == 1)
            {
                using var sign = value.Sign();
                return sign * magnitude;
            }
            using var negative = value < 0;
            return NullWhen(negative, magnitude);
        });
    }

    private static Expr NullColumn(Expr value)
    {
        using var missing = Lit((string?)null);
        using var numeric = missing.Cast<int>();
        return value * numeric;
    }

    internal static Expr NullWhen(Expr condition, Expr value)
    {
        using var missing = Lit((string?)null);
        using var untyped = missing.Cast(DataType.Null);
        return When(condition).Then(untyped).Otherwise(value);
    }
}
