using System;
using Expressif.Functions;
using Expressif.Library.Temporal.Conversion;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Temporal;

public class UnixTimeTest
{
    [Conformance]
    public void UnixToDatetime_Valid(decimal value, DateTime expected)
    {
        var result = new UnixToDateTime().Evaluate(value);
        Assert.That(result, Is.EqualTo(expected));
        Assert.That(result?.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [Conformance]
    public void UnixToDatetime_Range(decimal value, DateTime? expected)
        => Assert.That(new UnixToDateTime().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void UnixToDatetime_Invalid(object? value, DateTime? expected)
        => Assert.That(((IFunction)new UnixToDateTime()).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DatetimeToUnix_Valid(DateTime value, decimal expected)
        => Assert.That(((IFunction<DateTime?, decimal?>)new DateTimeToUnix()).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DatetimeToUnix_Offset(DateTimeOffset value, decimal expected)
        => Assert.That(((IFunction<DateTimeOffset?, decimal?>)new DateTimeToUnix()).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DatetimeToUnix_Invalid(object? value, decimal? expected)
        => Assert.That(new DateTimeToUnix().Evaluate(value), Is.EqualTo(expected));

    [Test]
    public void LocalTime_UsesUtcInstant()
        => Assert.That(new DateTimeToUnix().Evaluate(DateTime.UnixEpoch.ToLocalTime()), Is.EqualTo(0m));

    [Test]
    public void UnixSeconds_TruncateSubTickFractionsTowardZero()
        => Assert.That(new UnixToDateTime().Evaluate(-0.00000019m), Is.EqualTo(DateTime.UnixEpoch.AddTicks(-1)));

    [Test]
    public void Pipeline_RoundTripsNegativeFraction()
        => Assert.That(TestExpression.Create("-0.0000001 | unix-to-datetime | datetime-to-unix").Evaluate(null), Is.EqualTo(-0.0000001m));

    [Test]
    public void Pipeline_ResolvesAliases()
    {
        Assert.That(TestExpression.Create("0 | unix-to-dateTime").Evaluate(null), Is.EqualTo(DateTime.UnixEpoch));
        Assert.That(TestExpression.Create("#\"1970-01-01T00:00:01\" | dateTime-to-unix").Evaluate(null), Is.EqualTo(1m));
    }
}
