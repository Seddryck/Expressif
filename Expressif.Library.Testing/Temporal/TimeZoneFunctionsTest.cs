using System;
using Expressif.Library.Temporal;
using Expressif.Types;
using Expressif.Hosting;
using Expressif.Functions;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Temporal;

public class TimeZoneFunctionsTest
{
    [Test]
    public void SetToUtc_Valid()
    {
        var value = new DateTime(2023, 5, 1, 15, 0, 0);
        var result = (DateTimeOffset)new SetToUtc().Evaluate(value)!;
        Assert.That(result.EqualsExact(new DateTimeOffset(value, TimeSpan.Zero)), Is.True);
    }

    [Test]
    public void SetToLocal_Valid()
    {
        var value = new DateTime(2023, 5, 1, 15, 0, 0);
        var result = (DateTimeOffset)new SetToLocal().Evaluate(value)!;
        Assert.That(result.EqualsExact(new DateTimeOffset(value, TimeZoneInfo.Local.GetUtcOffset(value))), Is.True);
    }

    [Conformance]
    public void SetToOffset_Valid(string value, string offset, DateTimeOffset expected)
    {
        var parsed = QuotedLiteralRegistry.Default.Parse(value).Value;
        var result = (DateTimeOffset)new SetToOffset(() => offset).Evaluate(parsed)!;
        Assert.That(result.EqualsExact(expected), Is.True);
    }

    [Conformance]
    public void ToOffset_Valid(DateTimeOffset value, string offset, DateTimeOffset expected)
        => Assert.That(new ToOffset(() => offset).Evaluate(value)!.Value.EqualsExact(expected), Is.True);

    [Conformance]
    public void Offset_Valid(DateTimeOffset value, TimeSpan expected)
        => Assert.That(new Offset().Evaluate(value), Is.EqualTo(expected));

    [TestCase("#\"2026-07-15T10:00:00\" | set-to-offset(\"+02:00\")", "2026-07-15T10:00:00+02:00")]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | to-offset(\"-03:30\")", "2026-07-15T04:30:00-03:30")]
    [TestCase("#\"2026-07-15T10:00:00Z\" | utc-to-local(\"Europe/Brussels\")", "2026-07-15T12:00:00+02:00")]
    public void Expression_BindsOffsetOperations(string expression, string expected)
    {
        var result = ExpressifEnvironment.Default.CreateClosedExpression(expression).Evaluate(null);
        var parsed = (DateTimeOffset)QuotedLiteralRegistry.Default.Parse(expected).Value!;
        Assert.That(((DateTimeOffset)result!).EqualsExact(parsed), Is.True);
    }

    [Test]
    public void Expression_BindsOffsetExtraction()
        => Assert.That(ExpressifEnvironment.Default.CreateClosedExpression("#\"2026-07-15T10:00:00-03:30\" | offset").Evaluate(null),
            Is.EqualTo(TimeSpan.FromMinutes(-210)));

    [Test]
    public void TypedAssignmentContracts_HandleBothTemporalTypesAndNull()
    {
        var function = new SetToUtc();
        IFunction<DateTime?, DateTimeOffset?> datetime = function;
        IFunction<DateTimeOffset?, DateTimeOffset?> offset = function;
        var local = new DateTime(2026, 7, 15, 10, 0, 0);
        var expected = new DateTimeOffset(local, TimeSpan.Zero);
        Assert.Multiple(() =>
        {
            Assert.That(datetime.Evaluate(local)!.Value.EqualsExact(expected), Is.True);
            Assert.That(offset.Evaluate(new DateTimeOffset(local, TimeSpan.FromHours(2)))!.Value.EqualsExact(expected), Is.True);
            Assert.That(datetime.Evaluate(null), Is.Null);
            Assert.That(offset.Evaluate(null), Is.Null);
        });
    }

    [Test]
    public void Assignment_HandlesDateOnlyAndInvalidInput()
    {
        var function = new SetToUtc();
        Assert.Multiple(() =>
        {
            Assert.That(function.Evaluate(new DateOnly(2026, 7, 15)), Is.EqualTo(new DateTimeOffset(2026, 7, 15, 0, 0, 0, TimeSpan.Zero)));
            Assert.That(function.Evaluate("invalid"), Is.Null);
            Assert.That(function.Evaluate(null), Is.Null);
        });
    }

    [Test]
    public void SetToLocal_ReplacesExistingOffsetWithoutChangingClock()
    {
        var local = new DateTime(2026, 7, 15, 10, 0, 0);
        var input = new DateTimeOffset(local, TimeSpan.FromHours(5));
        var result = (DateTimeOffset)new SetToLocal().Evaluate(input)!;
        Assert.That(result.EqualsExact(new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local))), Is.True);
    }

    [Test]
    public void LocalToUtc_ValidatesOffsetAgainstZone()
    {
        var function = new LocalToUtc(() => "Europe/Brussels");
        var local = new DateTime(2026, 7, 15, 10, 0, 0);
        var valid = new DateTimeOffset(local, TimeSpan.FromHours(2));
        var invalid = new DateTimeOffset(local, TimeSpan.FromHours(1));
        Assert.Multiple(() =>
        {
            Assert.That(((DateTimeOffset)function.Evaluate(valid)!).EqualsExact(valid.ToUniversalTime()), Is.True);
            Assert.Throws<ArgumentException>(() => function.Evaluate(invalid));
        });
    }

    [Test]
    public void UtcToLocal_RejectsUnknownTimeZone()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new UtcToLocal(() => "not-a-zone").Evaluate(new DateTime(2026, 7, 15)));

    [Test]
    public void OffsetConversions_PreserveNull()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new ToOffset(() => "+02:00").Evaluate(null), Is.Null);
            Assert.That(new Offset().Evaluate(null), Is.Null);
        });
    }

    [TestCase("+14:01")]
    [TestCase("-15:00")]
    [TestCase("02:00")]
    [TestCase("+02:60")]
    public void SetToOffset_Invalid_Throws(string offset)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new SetToOffset(() => offset).Evaluate(new DateTime(2026, 7, 15)));

    [TestCase("2026-01-15T10:00:00Z", 1)]
    [TestCase("2026-07-15T10:00:00Z", 2)]
    public void UtcToLocal_OffsetReflectsDaylightSaving(string source, int hours)
    {
        var value = (DateTimeOffset)QuotedLiteralRegistry.Default.Parse(source).Value!;
        var result = (DateTimeOffset)new UtcToLocal(() => "Europe/Brussels").Evaluate(value)!;
        Assert.That(result.EqualsExact(value.ToOffset(TimeSpan.FromHours(hours))), Is.True);
    }
}
