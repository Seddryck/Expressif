using System;
using Expressif.Functions;

namespace Expressif.Library.Numeric.Arithmetic;

internal static class LogarithmicMath
{
    internal static double NaturalLog(decimal value)
    {
        // Preserve the decimal distance from one when conversion rounds the input.
        var x = (double)value;
        if (x == 1)
            return (double)(value - 1);

        return x is > 0.5 and < 2
            ? Math.Log(x) * ((double)(value - 1) / (x - 1))
            : Math.Log(x);
    }

    internal static decimal? ToDecimal(double value)
    {
        try
        {
            return (decimal)value;
        }
        catch (OverflowException)
        {
            return null;
        }
    }
}

/// <summary>
/// Returns Euler’s number raised to the input power.
/// </summary>
[Scope("numeric/arithmetic")]
[Function(prefix: "")]
public class Exp : BaseNumericFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => LogarithmicMath.ToDecimal(Math.Exp((double)numeric));
}

/// <summary>
/// Returns the natural logarithm of the input.
/// </summary>
[Scope("numeric/arithmetic")]
[Function(prefix: "")]
public class Ln : BaseNumericFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => numeric > 0 ? (decimal)LogarithmicMath.NaturalLog(numeric) : null;
}

/// <summary>
/// Returns the logarithm of the input in the specified base.
/// </summary>
[Scope("numeric/arithmetic")]
[Function(prefix: "")]
public class Log : BaseNumericFunction
{
    public Func<decimal?> Base { get; }

    /// <param name="base">The base of the logarithm.</param>
    public Log(Func<decimal?> @base)
        => Base = @base;

    protected override decimal? EvaluateNumeric(decimal numeric)
    {
        if (numeric <= 0 || Base() is not decimal basis || basis <= 0 || basis == 1)
            return null;

        return LogarithmicMath.ToDecimal(LogarithmicMath.NaturalLog(numeric) / LogarithmicMath.NaturalLog(basis));
    }
}

/// <summary>
/// Returns the base-10 logarithm of the input.
/// </summary>
[Scope("numeric/arithmetic")]
[Function(prefix: "", aliases: ["log-x"], Name = "log10")]
public class Log10 : BaseNumericFunction
{
    protected override decimal? EvaluateNumeric(decimal numeric)
        => numeric > 0 ? (decimal)(LogarithmicMath.NaturalLog(numeric) / Math.Log(10)) : null;
}
