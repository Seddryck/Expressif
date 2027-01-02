namespace Expressif.Library.Numeric.Trigonometry;

[Function(prefix: "")]
[Scope("numeric/trigonometry")]
public abstract class BaseTrigonometricFunction : BaseNumericFunction
{
    // Subtract in decimal so values just inside the unit circle stay distinct from ±1.
    protected static double UnitCircleComponent(decimal coordinate)
        => Math.Sqrt((double)(1 - coordinate) * (double)(1 + coordinate));

    protected static decimal? ToNumeric(double result)
        => Math.Abs(result) < (double)decimal.MaxValue ? (decimal)result : null;
}

/// <summary>
/// Returns the sine of the input angle in radians.
/// </summary>
public class Sin : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Sin((double)numeric));
}

/// <summary>
/// Returns the cosine of the input angle in radians.
/// </summary>
public class Cos : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Cos((double)numeric));
}

/// <summary>
/// Returns the tangent of the input angle in radians.
/// </summary>
public class Tan : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => Math.Abs(Math.Cos((double)numeric)) <= 1e-14 ? null : ToNumeric(Math.Tan((double)numeric));
}

/// <summary>
/// Returns the inverse sine of the input in radians.
/// </summary>
public class Asin : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => Math.Abs(numeric) > 1 ? null : ToNumeric(Math.Atan2((double)numeric, UnitCircleComponent(numeric)));
}

/// <summary>
/// Returns the inverse cosine of the input in radians.
/// </summary>
public class Acos : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => Math.Abs(numeric) > 1 ? null : ToNumeric(Math.Atan2(UnitCircleComponent(numeric), (double)numeric));
}

/// <summary>
/// Returns the inverse tangent of the input in radians.
/// </summary>
public class Atan : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Atan((double)numeric));
}

/// <summary>
/// Returns the angle in radians from the positive horizontal axis to the point (x, y).
/// </summary>
[Function(prefix: "", aliases: ["angle"])]
public class Atan2 : BaseTrigonometricFunction
{
    public Func<decimal?> X { get; }

    /// <param name="x">The horizontal coordinate of the point.</param>
    public Atan2(Func<decimal?> x)
        => X = x;

    protected override decimal? EvaluateNumeric(decimal numeric)
    {
        if (X() is not decimal x || (x == 0 && numeric == 0))
            return null;

        return ToNumeric(Math.Atan2(numeric == 0 ? 0 : (double)numeric, (double)x));
    }
}

/// <summary>
/// Returns the input angle converted from degrees to radians.
/// </summary>
public class ToRadians : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(double.DegreesToRadians((double)numeric));
}

/// <summary>
/// Returns the input angle converted from radians to degrees.
/// </summary>
public class ToDegrees : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(double.RadiansToDegrees((double)numeric));
}

/// <summary>
/// Returns the hyperbolic sine of the input.
/// </summary>
public class Sinh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Sinh((double)numeric));
}

/// <summary>
/// Returns the hyperbolic cosine of the input.
/// </summary>
public class Cosh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Cosh((double)numeric));
}

/// <summary>
/// Returns the hyperbolic tangent of the input.
/// </summary>
public class Tanh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Tanh((double)numeric));
}

/// <summary>
/// Returns the inverse hyperbolic sine of the input.
/// </summary>
public class Asinh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => ToNumeric(Math.Asinh((double)numeric));
}

/// <summary>
/// Returns the inverse hyperbolic cosine of the input.
/// </summary>
public class Acosh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => numeric switch
        {
            < 1 => null,
            < 2 => ToNumeric(2 * Math.Asinh(Math.Sqrt((double)(numeric - 1) / 2))),
            _ => ToNumeric(Math.Acosh((double)numeric)),
        };
}

/// <summary>
/// Returns the inverse hyperbolic tangent of the input.
/// </summary>
public class Atanh : BaseTrigonometricFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
    {
        if (Math.Abs(numeric) >= 1)
            return null;

        // Compute distances to the endpoints before conversion can round the input to ±1.
        return Math.Abs(numeric) < 0.5m
            ? ToNumeric(Math.Atanh((double)numeric))
            : ToNumeric(0.5 * Math.Log((double)(1 + numeric) / (double)(1 - numeric)));
    }
}
