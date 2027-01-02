using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

internal static class CommonFactor
{
    internal static ArithmeticTranslation Bind(int right, bool multiple)
    {
        if (right == int.MinValue)
            throw new NotSupportedException("The absolute divisor must fit Int32.");
        var factors = PrimePowers(Math.Abs(right)).ToArray();
        return new(value =>
        {
            using var integer = value.Cast<int>(strict: false);
            using var fractional = value != integer;
            using var wide = integer.Cast<long>();
            using var magnitude = wide.Abs();
            using var result = Calculate(magnitude, Math.Abs(right), multiple, factors);
            using var numeric = result * 1m;
            return ArithmeticTranslation.NullWhen(fractional, numeric);
        }, Scale: 0);
    }

    private static Expr Calculate(Expr left, int right, bool multiple, (long Prime, long Power)[] factors)
    {
        if (right == 0)
        {
            if (multiple)
                return left * 0;
            using var zero = left == 0;
            return ArithmeticTranslation.NullWhen(zero, left);
        }

        // Each prime contributes one factor for each successive power dividing both operands.
        // Factoring the bound literal limits the number of native tests to at most 30.
        using var zeroes = left * 0;
        var gcd = zeroes + 1;
        foreach (var (prime, power) in factors)
        {
            using var previous = gcd;
            using var divisor = Lit(power);
            using var remainder = left % divisor;
            using var divides = remainder == 0;
            using var factor = When(divides).Then(prime).Otherwise(1);
            gcd = previous * factor;
        }
        if (!multiple)
            return gcd;
        using (gcd)
        {
            using var quotient = left.FloorDiv(gcd);
            using var product = quotient * right;
            using var wrapped = product.Cast<int>(strict: false, wrapNumerical: true);
            return wrapped.Abs();
        }
    }

    private static IEnumerable<(long Prime, long Power)> PrimePowers(int remaining)
    {
        for (long prime = 2; prime * prime <= remaining; prime++)
        {
            long power = 1;
            while (remaining % prime == 0)
            {
                power *= prime;
                remaining /= (int)prime;
                yield return (prime, power);
            }
        }
        if (remaining > 1)
            yield return (remaining, remaining);
    }
}
