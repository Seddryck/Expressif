using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

internal static class DecimalPower
{
    internal static UInt128? Exponent(LogicalCall call)
        => (call.Function.CanonicalName, call.Arguments) switch
        {
            ("numeric::square-power", []) => 2,
            ("numeric::cube-power", []) => 3,
            ("numeric::power", [{ IsSpread: false, Parameter.Name: "exponent", Value: LogicalLiteral { Type: "decimal", Value: decimal n } }])
                when n >= 0 && decimal.IsInteger(n) => (UInt128)n,
            _ => null,
        };

    internal static int ResultScale(int scale, UInt128 exponent)
        => Math.Min(28, scale * (int)UInt128.Min(28, exponent));

    internal static Expr Apply(Expr value, LazyFrame? source, int scale, UInt128 exponent)
    {
        if (exponent == 0)
        {
            // Derive the constant from the column to retain nulls and row count.
            using var zeros = value * 0m;
            return zeros + 1m;
        }
        if (exponent == 1)
            return value * 1m;

        // Decimal multiplication keeps the larger operand scale. Reserve enough
        // places for the final product while leaving room for its integral digits.
        if (source is not null && scale == 28)
        {
            using var projection = source.Select(value);
            using var schema = projection.CollectSchema();
            using var input = schema.DataTypes.Single();
            scale = input.Kind == DataTypeKind.Decimal ? (int)input.Scale : 0;
        }
        using var type = DataType.Decimal(38, ResultScale(scale, exponent));
        using var promoted = value.Cast(type);
        return Raise(promoted, exponent);
    }

    private static Expr Raise(Expr value, UInt128 exponent)
    {
        if (exponent == 1)
            return value.Clone();
        using var half = Raise(value, exponent >> 1);
        if ((exponent & 1) == 0)
            return Square(half, exponent);
        using var square = Square(half, exponent);
        return square * value;
    }

    private static Expr Square(Expr half, UInt128 exponent)
    {
        if (exponent <= 16)
            return half * half;

        // Reference the previous expression once for large powers. Duplicating
        // its tree at every level would grow the query in proportion to the exponent.
        using var list = ConcatList(half);
        using var item = Element();
        using var product = item * item;
        using var squared = list.List.Eval(product);
        return squared.List.First();
    }
}
