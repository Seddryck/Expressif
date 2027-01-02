using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

internal static class ArithmeticPredicate
{
    internal static Func<Expr, Expr> Bind(LogicalCall call)
    {
        var op = call.Function.CanonicalName;
        var (modulus, expected) = (op, call.Arguments) switch
        {
            ("numeric::is-even" or "numeric::is-odd", []) => (2m, 0m),
            ("numeric::is-divisible-by", [var divisor]) => (Literal(divisor, "divisor"), 0m),
            ("numeric::has-remainder", [var divisor, var remainder]) => (Literal(divisor, "modulus"), Literal(remainder, "remainder")),
            _ => throw new NotSupportedException($"Unsupported arguments for '{op}'."),
        };
        if (modulus == 0)
            throw new NotSupportedException($"Predicate '{op}' requires a nonzero divisor.");

        return value =>
        {
            // Polars uses floor modulo. Expressif uses the dividend's sign, so
            // take the remainder of magnitudes and restore that sign for comparison.
            using var promoted = value * 1m;
            using var magnitude = promoted.Abs();
            using var divisor = Lit(Math.Abs(modulus));
            using var remainder = magnitude % divisor;
            using var target = Lit(Math.Abs(expected));
            using var matches = op == "numeric::is-odd" ? remainder != target : remainder == target;
            if (expected == 0)
                return matches.FillNull(false);

            using var sameSign = expected > 0 ? promoted > 0 : promoted < 0;
            using var signed = sameSign & matches;
            return signed.FillNull(false);
        };
    }

    private static decimal Literal(LogicalArgument argument, string name)
        => argument is { IsSpread: false, Value: LogicalLiteral { Type: "decimal", Value: decimal number } } && argument.Parameter.Name == name
            ? number : throw new NotSupportedException($"Expected a numeric literal for '{name}'.");
}
