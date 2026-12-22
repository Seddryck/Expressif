using System;
using System.Globalization;
using System.Linq;
using Expressif.Values.Casters;

namespace Expressif.Library.Temporal;

public abstract class BaseTimeZoneFunction : IFunction<DateTime?, DateTimeOffset?>, IFunction<DateTimeOffset?, DateTimeOffset?>
{
    DateTimeOffset? IFunction<DateTime?, DateTimeOffset?>.Evaluate(DateTime? value)
        => value.HasValue ? EvaluateDateTime(value.Value) : null;

    DateTimeOffset? IFunction<DateTimeOffset?, DateTimeOffset?>.Evaluate(DateTimeOffset? value)
        => value.HasValue ? EvaluateDateTimeOffset(value.Value) : null;

    public object? Evaluate(object? value) => value switch
    {
        DateTime dateTime => EvaluateDateTime(dateTime),
        DateTimeOffset offset => EvaluateDateTimeOffset(offset),
        DateOnly date => EvaluateDateTime(date.ToDateTime(TimeOnly.MinValue)),
        _ when value is not null && new DateTimeCaster().TryCast(value, out var dateTime) => EvaluateDateTime(dateTime),
        _ => null,
    };

    protected abstract DateTimeOffset EvaluateDateTime(DateTime value);
    protected abstract DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value);

    protected static DateTimeOffset AssignOffset(DateTime value, TimeSpan offset)
        => new(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), offset);

    protected static DateTimeOffset AssignZone(DateTime value, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, zone);
        return AssignOffset(local, local - utc);
    }
}

public abstract class BaseTimeZoneParameteredFunction : BaseTimeZoneFunction
{
    public Func<string> TimeZoneLabel { get; }

    protected BaseTimeZoneParameteredFunction(Func<string> timeZoneLabel)
        => TimeZoneLabel = timeZoneLabel;

    protected TimeZoneInfo InstantiateTimeZoneInfo(string label)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(label, out var zone))
            return zone;

        return TimeZoneInfo.GetSystemTimeZones().SingleOrDefault(candidate => Tokenize(candidate.DisplayName).Contains(label.Replace(" ", string.Empty)))
            ?? throw new ArgumentOutOfRangeException(nameof(label), label, "The time zone is not available on this computer.");
    }

    private static string[] Tokenize(string label) => label.Replace("(", ",")
        .Replace(")", ",").Replace(":", ",").Replace(" ", string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>Converts an instant to the supplied time zone, preserving its applicable UTC offset.</summary>
[Function(prefix: "")]
public class UtcToLocal : BaseTimeZoneParameteredFunction
{
    /// <param name="timeZoneLabel">The time-zone identifier or display-name label to convert to.</param>
    public UtcToLocal(Func<string> timeZoneLabel)
        : base(timeZoneLabel) { }

    protected override DateTimeOffset EvaluateDateTime(DateTime value)
        => EvaluateDateTimeOffset(AssignOffset(value, TimeSpan.Zero));

    protected override DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value)
        => TimeZoneInfo.ConvertTime(value, InstantiateTimeZoneInfo(TimeZoneLabel.Invoke()));
}

/// <summary>Converts a datetime in the supplied time zone to UTC.</summary>
[Function(prefix: "")]
public class LocalToUtc : BaseTimeZoneParameteredFunction
{
    /// <param name="timeZoneLabel">The time-zone identifier or display-name label of the input value.</param>
    public LocalToUtc(Func<string> timeZoneLabel)
        : base(timeZoneLabel) { }

    protected override DateTimeOffset EvaluateDateTime(DateTime value)
        => AssignZone(value, InstantiateTimeZoneInfo(TimeZoneLabel.Invoke())).ToUniversalTime();

    protected override DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value)
    {
        var zone = InstantiateTimeZoneInfo(TimeZoneLabel.Invoke());
        if (zone.GetUtcOffset(value) != value.Offset)
            throw new ArgumentException("The input offset does not match the specified time zone.", nameof(value));
        return value.ToUniversalTime();
    }
}

/// <summary>Assigns UTC while preserving the local date and clock time.</summary>
[Function(prefix: "")]
public class SetToUtc : BaseTimeZoneFunction
{
    protected override DateTimeOffset EvaluateDateTime(DateTime value) => AssignOffset(value, TimeSpan.Zero);
    protected override DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value) => EvaluateDateTime(value.DateTime);
}

/// <summary>Assigns the system local UTC offset while preserving the local date and clock time.</summary>
[Function(prefix: "")]
public class SetToLocal : BaseTimeZoneFunction
{
    protected override DateTimeOffset EvaluateDateTime(DateTime value) => AssignZone(value, TimeZoneInfo.Local);
    protected override DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value) => EvaluateDateTime(value.DateTime);
}

/// <summary>Assigns a UTC offset while preserving the local date and clock time.</summary>
[Function(prefix: "")]
public sealed class SetToOffset : BaseTimeZoneFunction
{
    private readonly Func<string> offset;

    /// <param name="offset">The UTC offset in signed HH:mm format.</param>
    public SetToOffset(Func<string> offset) => this.offset = offset;

    protected override DateTimeOffset EvaluateDateTime(DateTime value) => AssignOffset(value, UtcOffset.Parse(offset.Invoke()));
    protected override DateTimeOffset EvaluateDateTimeOffset(DateTimeOffset value) => EvaluateDateTime(value.DateTime);
}

/// <summary>Converts an offset-bearing datetime to the specified UTC offset while preserving the instant.</summary>
[Function(prefix: "")]
public sealed class ToOffset : Function<DateTimeOffset?, DateTimeOffset?>
{
    private readonly Func<string> offset;

    /// <param name="offset">The UTC offset in signed HH:mm format.</param>
    public ToOffset(Func<string> offset) => this.offset = offset;

    public override DateTimeOffset? Evaluate(DateTimeOffset? value)
        => value?.ToOffset(UtcOffset.Parse(offset.Invoke()));
}

/// <summary>Returns the UTC offset of the datetime as a signed duration.</summary>
[Function(prefix: "")]
public sealed class Offset : Function<DateTimeOffset?, TimeSpan?>
{
    public override TimeSpan? Evaluate(DateTimeOffset? value) => value?.Offset;
}

internal static class UtcOffset
{
    public static TimeSpan Parse(string text)
    {
        if (text.Length != 6 || (text[0] != '+' && text[0] != '-')
            || !TimeSpan.TryParseExact(text[1..], @"hh\:mm", CultureInfo.InvariantCulture, out var offset)
            || offset > TimeSpan.FromHours(14))
            throw new ArgumentOutOfRangeException(nameof(text), text, "A UTC offset must be in signed HH:mm format, between -14:00 and +14:00.");

        return text[0] == '-' ? -offset : offset;
    }
}
