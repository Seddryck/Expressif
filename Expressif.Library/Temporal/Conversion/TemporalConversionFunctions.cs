using System;
using System.Globalization;
using Expressif.Values;
using Expressif.Values.Casters;
using Expressif.Values.Special;
using Expressif.Library.Temporal;

namespace Expressif.Library.Temporal.Conversion;

/// <summary>
/// Returns the date at midnight of the argument dateTime.
/// </summary>
[Function(prefix: "", aliases: ["dateTime-to-date"])]
[Scope("temporal/conversion")]
public class DateTimeToDate : BaseTemporalFunction<DateTime?>
{
    protected override object EvaluateDateTime(DateTime value) => value.Date;
}

/// <summary>
/// Returns the dateTime argument except if the value is `null` then it returns the parameter value.
/// </summary>
[Function(prefix: "")]
[Scope("temporal/conversion")]
public class NullToDate : BaseTemporalFunction
{
    public Func<DateTime> Default { get; }

    /// <param name="default">The dateTime to be returned if the argument is `null`.</param>
    public NullToDate(Func<DateTime> @default)
        => Default = @default;

    protected override object EvaluateNull() => Default.Invoke();
    protected override object EvaluateDateTime(DateTime value) => value;
}

/// <summary>
/// Returns the dateTime argument except if the value is not a valid dateTime then it returns the parameter value.
/// </summary>
[Function(prefix: "")]
[Scope("temporal/conversion")]
public class InvalidToDate : BaseTemporalFunction
{
    public Func<DateTime> Default { get; }

    /// <param name="default">The dateTime to be returned if the argument is not a valid dateTime.</param>
    public InvalidToDate(Func<DateTime> @default)
        => Default = @default;

    protected override object EvaluateNull() => Expressif.Values.Special.Null.Instance;
    protected override object EvaluateDateTime(DateTime value) => value;
    protected override object? EvaluateUncasted(object value)
    {
        if (Expressif.Values.Special.Null.Instance.Equals(value))
            return EvaluateNull();

        var caster = new DateTimeCaster();

        try { return caster.Cast(value); }
        catch { return Default.Invoke(); }
    }
}

/// <summary>Returns the UTC date and clock time represented by an offset-bearing datetime, discarding the offset.</summary>
[Function(prefix: "", Name = "datetimeoffset-to-utc-datetime")]
[Scope("temporal/conversion")]
public sealed class DateTimeOffsetToUtcDateTime : Function<DateTimeOffset?, DateTime?>
{
    public override DateTime? Evaluate(DateTimeOffset? value) => value?.UtcDateTime;
}

/// <summary>Converts seconds since 1970-01-01T00:00:00Z to a UTC date-time.</summary>
[Function(prefix: "", aliases: ["unix-to-dateTime"], Name = "unix-to-datetime")]
[Scope("temporal/conversion")]
public sealed class UnixToDateTime : Function<decimal?, DateTime?>
{
    public override DateTime? Evaluate(decimal? value)
    {
        if (value is null or < -62135596800m or > 253402300799.9999999m)
            return null;

        return DateTime.UnixEpoch.AddTicks((long)(value.Value * TimeSpan.TicksPerSecond));
    }
}

/// <summary>Returns the elapsed seconds since 1970-01-01T00:00:00Z, including fractional seconds.</summary>
[Function(prefix: "", aliases: ["dateTime-to-unix"], Name = "datetime-to-unix")]
[Scope("temporal/conversion")]
public sealed class DateTimeToUnix : BaseTemporalFunction<decimal?>
{
    protected override object EvaluateDateTime(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
        return (utc.Ticks - DateTime.UnixEpoch.Ticks) / (decimal)TimeSpan.TicksPerSecond;
    }

    protected override object EvaluateDateTimeOffset(DateTimeOffset value) => EvaluateDateTime(value.UtcDateTime);
    protected override object? EvaluateUncasted(object value) => null;
}
