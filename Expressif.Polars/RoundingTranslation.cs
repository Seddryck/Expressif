using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

internal static class RoundingTranslation
{
    internal static ArithmeticTranslation? TryBind(LogicalCall call, int scale)
        => (call.Function.CanonicalName, call.Arguments) switch
        {
            ("numeric::ceiling", []) => Rounded(value => value.Ceil(), 0),
            ("numeric::floor", []) => Rounded(value => value.Floor(), 0),
            ("numeric::integer", []) => Round(0, scale),
            ("numeric::round", [var digits]) => Round(PolarsTranslator.NumericLiteral(digits, "digits"), scale),
            ("numeric::clip", [var min, var max]) => Clip(PolarsTranslator.NumericLiteral(min, "min"), PolarsTranslator.NumericLiteral(max, "max"), scale),
            _ => null,
        };

    private static ArithmeticTranslation Rounded(Func<Expr, Expr> operation, int scale)
        => new(value =>
        {
            using var numeric = value * 1m;
            return operation(numeric);
        }, Scale: scale);

    private static ArithmeticTranslation Round(decimal digits, int scale)
    {
        if (digits is < 0 or > 28 || !decimal.IsInteger(digits))
            throw new NotSupportedException("Round requires an integer digits literal from 0 through 28.");
        return Rounded(value => value.Round((uint)digits, RoundMode.HalfToEven), Math.Min(scale, (int)digits));
    }

    private static ArithmeticTranslation Clip(decimal min, decimal max, int scale)
        => new(value =>
        {
            // Expressif checks the lower bound first, including when min exceeds max.
            using var lower = Lit(min);
            using var upper = Lit(max);
            using var below = value < lower;
            using var above = value > upper;
            using var capped = When(above).Then(upper).Otherwise(value);
            return When(below).Then(lower).Otherwise(capped);
        }, Scale: Math.Max(scale, Math.Max(min.Scale, max.Scale)));
}
