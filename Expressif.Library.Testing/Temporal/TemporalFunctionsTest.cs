using Expressif.Library.Temporal.Calendar;
using Expressif.Library.Temporal.Conversion;
using Expressif.Library.Text.Conversion;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Expressif.Functions;
using Expressif.Library.Temporal;
using Expressif.Library.Text;
using Expressif.Testing.Conformance;
using Expressif.Values.Special;
using NUnit.Framework;

namespace Expressif.Testing.Temporal;

[TestFixture]
public class TemporalFunctionsTest
{
    [Conformance]
    public void CircularDistance_Valid_Reference(object? input, object? reference, TimeSpan? expected)
        => Assert.That(
            new CircularDistance(() => ParseTime(reference)).Evaluate(ParseTime(input)),
            Is.EqualTo(expected));

    private static TimeOnly? ParseTime(object? value)
        => value is null || Null.Instance.Equals(value)
            ? null
            : TimeOnly.Parse((string)value, CultureInfo.InvariantCulture);

    [Test]
    public void CircularDistance_ExposesClosedTimeContract()
    {
        IFunction<TimeOnly?, TimeSpan?> function = new CircularDistance(() => new TimeOnly(1, 0));

        Assert.That(function.Evaluate(new TimeOnly(23, 45)), Is.EqualTo(TimeSpan.FromMinutes(75)));
    }

    [Test]
    public void CircularDistance_BindsByCanonicalName()
    {
        var expression = TestExpression.Create("circular-distance(#\"01:00:00\")");

        Assert.That(expression.Evaluate(new TimeOnly(23, 45)), Is.EqualTo(TimeSpan.FromMinutes(75)));
    }

    [Conformance]
    public void DurationBetween_Valid_Previous(object input, object previous, TimeSpan? expected)
        => Assert.That(new DurationBetween(() => previous).Evaluate(input), Is.EqualTo(expected));

    [TestCase("#\"2026-07-15T00:30:00+02:00\" | hour-of-day", 0)]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | day-of-month", 15)]
    public void DateTimeOffset_LocalComponents(string expression, int expected)
        => Assert.That(TestExpression.Create(expression).Evaluate(null), Is.EqualTo(expected));

    [TestCase("#\"2026-01-31T23:59:59.1234567-03:30\" | next-month", "2026-02-28T23:59:59.1234567-03:30")]
    [TestCase("#\"2024-02-29T01:00:00.1234567+02:00\" | change-of-year(2025)", "2025-02-28T01:00:00.1234567+02:00")]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | first-of-month", "2026-07-01T00:00:00+02:00")]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | floor-hour", "2026-07-15T00:00:00+02:00")]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | next-day | to-offset(\"+00:00\")", "2026-07-15T22:30:00+00:00")]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | clamp(#\"2026-07-15T00:00:00Z\", #\"2026-07-15T12:00:00Z\")", "2026-07-15T02:00:00+02:00")]
    public void DateTimeOffset_ArithmeticPreservesOffset(string expression, string expected)
    {
        var result = (DateTimeOffset)TestExpression.Create(expression).Evaluate(null)!;
        Assert.That(result.EqualsExact(DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture)), Is.True);
    }

    [Test]
    public void DateTimeOffset_DurationUsesInstants()
    {
        var result = TestExpression.Create("#\"2026-07-15T10:00:00+02:00\" | duration-between(#\"2026-07-15T07:00:00Z\")").Evaluate(null);
        Assert.That(result, Is.EqualTo(TimeSpan.FromHours(1)));
    }

    [Test]
    public void OffsetTemporalFunctions_ExposeTypedContractsAndPreserveNull()
    {
        var value = new DateTimeOffset(2026, 7, 15, 0, 30, 0, TimeSpan.FromHours(2));
        IFunction<DateTimeOffset?, DateTimeOffset?> next = new NextDay();
        IFunction<DateTimeOffset?, int?> hour = new HourOfDay();
        Assert.Multiple(() =>
        {
            Assert.That(next.Evaluate(value)!.Value.EqualsExact(value.AddDays(1)), Is.True);
            Assert.That(next.Evaluate(null), Is.Null);
            Assert.That(hour.Evaluate(value), Is.EqualTo(0));
            Assert.That(hour.Evaluate(null), Is.Null);
            Assert.That(new ChangeOfHour(() => 24).Evaluate(value), Is.SameAs(Null.Instance));
        });
    }

    [Test]
    public void OffsetClamp_RejectsMixedBoundsAndPreservesInputOffset()
    {
        var value = new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.FromHours(2));
        var min = value.AddHours(-1).ToUniversalTime();
        var max = value.AddHours(1).ToUniversalTime();
        Assert.Multiple(() =>
        {
            Assert.That(((DateTimeOffset)new Clamp(() => min, () => max).Evaluate(value)!).EqualsExact(value), Is.True);
            Assert.That(((DateTimeOffset)new Clamp(() => min, () => max).Evaluate(value.AddHours(2))!).EqualsExact(max.ToOffset(value.Offset)), Is.True);
            Assert.That(new Clamp(() => min.DateTime, () => max).Evaluate(value), Is.Null);
            Assert.That(new Clamp(() => min, () => max.DateTime).Evaluate(value), Is.Null);
            Assert.That(new Clamp(() => min, () => max).Evaluate(value.DateTime), Is.Null);
            Assert.That(new Clamp(() => min.DateTime, () => max).Evaluate(value.DateTime), Is.Null);
        });
    }

    [Conformance]
    public void NextMonth_Valid_Offset(DateTimeOffset value, DateTimeOffset expected)
        => Assert.That(((DateTimeOffset)new NextMonth().Evaluate(value)!).EqualsExact(expected), Is.True);

    [Conformance]
    public void DurationBetween_Valid_Offset(DateTimeOffset value, DateTimeOffset previous, TimeSpan expected)
        => Assert.That(new DurationBetween(() => previous).Evaluate(value), Is.EqualTo(expected));

    [Test]
    public void DurationBetween_MixedTypes_ReturnsNull()
    {
        var value = new DateTime(2026, 7, 15, 10, 0, 0);
        var offset = new DateTimeOffset(value, TimeSpan.FromHours(2));
        Assert.Multiple(() =>
        {
            Assert.That(new DurationBetween(() => value).Evaluate(offset), Is.Null);
            Assert.That(new DurationBetween(() => offset).Evaluate(value), Is.Null);
        });
    }

    [Conformance]
    public void DatetimeoffsetToUtcDatetime_Valid(DateTimeOffset value, DateTime expected)
        => Assert.That(new DateTimeOffsetToUtcDateTime().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void Clamp_Valid(object value, DateTime min, DateTime max, DateTime expected)
        => Assert.That(new Clamp(() => min, () => max)
            .Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void NextDay_Valid(object value, DateTime expected)
        => Assert.That(new NextDay().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void NextMonth_Valid(object value, DateTime expected)
        => Assert.That(new NextMonth().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void NextYear_Valid(object value, DateTime expected)
        => Assert.That(new NextYear().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void PreviousDay_Valid(object value, DateTime expected)
        => Assert.That(new PreviousDay().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void PreviousMonth_Valid(object value, DateTime expected)
        => Assert.That(new PreviousMonth().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void PreviousYear_Valid(object value, DateTime expected)
        => Assert.That(new PreviousYear().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void SetTime_Valid(object value, string instant, DateTime expected)
        => Assert.That(new SetTime(() => instant).Evaluate(value)
            , Is.EqualTo(expected));

    [TestCase("en-US", "dateTime-to-set-time(#\"07:00:00\")", 0)]
    [TestCase("fr-BE", "dateTime-to-set-time(#\"07:00:00\")", 0)]
    [TestCase("en-US", "set-time(#\"07:00:42\")", 42)]
    [TestCase("fr-BE", "set-time(#\"07:00:42\")", 42)]
    [TestCase("en-US", "dateTime-to-set-time(\"07:00:00\")", 0)]
    [TestCase("fr-BE", "dateTime-to-set-time(\"07:00:00\")", 0)]
    public void SetTime_BindsTimeUnderDifferentCultures(string culture, string text, int seconds)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var expression = TestExpression.Create(text);

            Assert.That(expression.Evaluate(new DateTime(2019, 10, 1, 6, 0, 0)),
                Is.EqualTo(new DateTime(2019, 10, 1, 7, 0, seconds)));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Conformance]
    public void FloorHour_Valid(object value, DateTime expected)
        => Assert.That(new FloorHour().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CeilingHour_Valid(object value, DateTime expected)
        => Assert.That(new CeilingHour().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void FloorMinute_Valid(object value, DateTime expected)
        => Assert.That(new FloorMinute().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CeilingMinute_Valid(object value, DateTime expected)
        => Assert.That(new CeilingMinute().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void Forward_Valid(object value, string timeSpan, int times, DateTime expected)
        => Assert.That(new Forward(() => TimeOnly.Parse(timeSpan, CultureInfo.InvariantCulture), () => times)
            .Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void Backward_Valid(object value, string timeSpan, int times, DateTime expected)
    => Assert.That(new Backward(() => TimeOnly.Parse(timeSpan, CultureInfo.InvariantCulture), () => times)
        .Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void Age_Valid_FixedCurrentDate(object? value, DateTime currentDate, int? expected)
    {
        var context = EvaluationContext.CreateBuilder()
            .AddValue("current-date", currentDate)
            .Build();
        var expression = new Expression(new Age()).WithContext(context);

        Assert.That(expression.Evaluate(value), Is.EqualTo(expected));
    }

    [Test]
    public void Age_Default_Current_Date()
        => Assert.That(new Age().Evaluate(DateTime.Today.AddYears(-20)), Is.EqualTo(20));

    [Conformance]
    public void CatholicCalendar_Valid(object value, string @event, DateTime expected)
        => Assert.That(new CatholicCalendar(() => @event).Evaluate(value), Is.EqualTo(expected));

    [Test]
    public void CatholicCalendar_Null_UnknownEvent()
        => Assert.That(new CatholicCalendar(() => "unknown").Evaluate(2023), Is.Null);

    [Test]
    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Unspecified)]
    public void CatholicCalendar_Valid_Kind(DateTimeKind expected)
        => Assert.That(((DateTime)new CatholicCalendar(() => "Christmas", () => expected.ToString()).Evaluate(2023)!).Kind, Is.EqualTo(expected));

    [Conformance]
    public void UtcToLocal_Valid_RomanceStandardTime(object value, string timeZone, DateTimeOffset expected)
        => Assert.That(new UtcToLocal(() => timeZone).Evaluate(value)
        , Is.EqualTo(expected).WithSameOffset);

    [Conformance]
    public void UtcToLocal_Valid_CityName(object value, string city, DateTimeOffset expected)
        => Assert.That(new UtcToLocal(() => city).Evaluate(value)
            , Is.EqualTo(expected).WithSameOffset);

    [Conformance]
    public void LocalToUtc_Valid_RomanceStandardTime(object value, string timeZone, DateTimeOffset expected)
        => Assert.That(new LocalToUtc(() => timeZone).Evaluate(value)
            , Is.EqualTo(expected).WithSameOffset);

    [Conformance]
    public void LocalToUtc_Valid_CityName(object value, string city, DateTimeOffset expected)
        => Assert.That(new LocalToUtc(() => city).Evaluate(value)
            , Is.EqualTo(expected).WithSameOffset);

    [Conformance]
    public void DateTimeToDate_Valid(object value, DateTime expected)
        => Assert.That(new DateTimeToDate().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DateTimeToDate_Valid_DateOnly(DateOnly value, DateTime expected)
        => Assert.That(new DateTimeToDate().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DateTimeToDate_Valid_DateTimeOffset(DateTimeOffset value, DateTime expected)
        => Assert.That(new DateTimeToDate().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void DateTimeToDate_Invalid(object? value, DateTime? expected)
        => Assert.That(new DateTimeToDate().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void NullToDate_Valid(object value, DateTime defaultValue, DateTime expected)
        => Assert.That(new NullToDate(() => defaultValue).Evaluate(value)
            , Is.EqualTo(expected));

    [Conformance]
    public void InvalidToDate_Valid(object? value, DateTime defaultValue, DateTime? expected)
        => Assert.That(new InvalidToDate(() => defaultValue).Evaluate(value)
            , Is.EqualTo(expected == null ? Null.Instance : expected));

    [Test]
    [TestCase(typeof(DBNull), "2001-01-01")]
    public void InvalidToDate_DBNull_Valid(Type type, DateTime? expected)
        => Assert.That(new InvalidToDate(() => new DateTime(2001, 1, 1)).Evaluate(
            type.GetField("Value", BindingFlags.Static | BindingFlags.Public)!.GetValue(null))
            , Is.EqualTo(Null.Instance));

    [Test]
    [TestCase("2018-02-01 00:00:00", "2018-02-01")]
    [TestCase("2018-02-01 07:00:00", "2018-02-01")]
    [TestCase("2018-02-12 07:00:00", "2018-02-01")]
    [TestCase(null, null)]
    [TestCase("(null)", null)]
    public void FirstOfMonth_Valid(object? value, DateTime? expected)
    {
        var function = new FirstOfMonth();
        var result = function.Evaluate(value);
        if (expected == new DateTime(1, 1, 1))
            Assert.That(result, Is.Null);
        else
            Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("2018-02-01 00:00:00", "2018-01-01")]
    [TestCase("2018-02-01 07:00:00", "2018-01-01")]
    [TestCase("2018-02-12 07:00:00", "2018-01-01")]
    [TestCase(null, null)]
    [TestCase("(null)", null)]
    public void FirstOfYear_Valid(object? value, DateTime? expected)
    {
        var function = new FirstOfYear();
        var result = function.Evaluate(value);
        if (expected == new DateTime(1, 1, 1))
            Assert.That(result, Is.Null);
        else
            Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("2018-02-01 00:00:00", "2018-02-28")]
    [TestCase("2018-02-01 07:00:00", "2018-02-28")]
    [TestCase("2018-02-12 07:00:00", "2018-02-28")]
    [TestCase("2020-02-12 07:00:00", "2020-02-29")]
    [TestCase(null, null)]
    [TestCase("(null)", null)]
    public void LastOfMonth_Valid(object? value, DateTime? expected)
    {
        var function = new LastOfMonth();
        var result = function.Evaluate(value);
        if (expected == new DateTime(1, 1, 1))
            Assert.That(result, Is.Null);
        else
            Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("2018-02-01 00:00:00", "2018-12-31")]
    [TestCase("2018-02-01 07:00:00", "2018-12-31")]
    [TestCase("2018-02-12 07:00:00", "2018-12-31")]
    [TestCase(null, null)]
    [TestCase("(null)", null)]
    public void LastOfYear_Valid(object? value, DateTime? expected)
    {
        var function = new LastOfYear();
        var result = function.Evaluate(value);
        if (expected == new DateTime(1, 1, 1))
            Assert.That(result, Is.Null);
        else
            Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("2019-11-01T19:58Z", "yyyy-MM-ddTHH:mmZ", "Brussels", "2019-11-01 20:58:00")]
    [TestCase("2019-10-01T19:58Z", "yyyy-MM-ddTHH:mmZ", "Brussels", "2019-10-01 21:58:00")]
    [TestCase("2019-10-01T19:58Z", "yyyy-MM-ddTHH:mmZ", "Moscow", "2019-10-01 22:58:00")]
    [TestCase("2019-10-01T19:58Z", "yyyy-MM-ddTHH:mmZ", "Pacific Standard Time", "2019-10-01 12:58:00")]
    public void TextToDateThenTimeAndUtcToLocal_Valid(string value, string format, string timeZone, DateTime expected)
    {
        var textToDateTime = new TextToDateTime(() => format);
        var utcToLocal = new UtcToLocal(() => timeZone);
        var result = utcToLocal.Evaluate(textToDateTime.Evaluate(value));
        Assert.Multiple(() =>
        {
            Assert.That(((DateTimeOffset)result!).DateTime, Is.EqualTo(expected));
            Assert.That(((DateTimeOffset)result!).UtcDateTime, Is.EqualTo(DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal)));
        });
    }
}
