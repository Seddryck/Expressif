using Expressif.Library.Temporal.Calendar;
using Expressif.Library.Temporal;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Temporal;

[TestFixture]
public class IntervalTest
{
    [Test]
    public void IntervalBuilder_HandlesOffsetBoundsAndInfinity()
    {
        var builder = new IntervalBuilder();
        var lower = (Interval<DateTimeOffset>)builder.Create("I[#\"2026-07-15T10:00:00+02:00\", +INF]");
        var upper = (Interval<DateTimeOffset>)builder.Create("I[-INF, #\"2026-07-15T10:00:00+02:00\"]");
        var instant = new DateTimeOffset(2026, 7, 15, 8, 0, 0, TimeSpan.Zero);
        Assert.Multiple(() =>
        {
            Assert.That(lower.LowerBound, Is.EqualTo(instant));
            Assert.That(lower.UpperBound, Is.EqualTo(DateTimeOffset.MaxValue));
            Assert.That(upper.LowerBound, Is.EqualTo(DateTimeOffset.MinValue));
            Assert.That(upper.UpperBound, Is.EqualTo(instant));
            Assert.That(() => builder.Create("I[#\"2026-07-15T10:00:00+02:00\", #\"2026-07-15T10:00:00\"]"), Throws.TypeOf<InvalidOperationException>());
        });
    }

    [Test]
    public void IntervalBuilder_TextBoundsPreserveExplicitOffsets()
    {
        var builder = new IntervalBuilder();
        var result = (Interval<DateTimeOffset>)builder.Create('[', "2026-07-15T10:00:00+02:00", "2026-07-15T09:30:00Z", ']');
        Assert.Multiple(() =>
        {
            Assert.That(result.LowerBound.Offset, Is.EqualTo(TimeSpan.FromHours(2)));
            Assert.That(result.UpperBound.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(() => builder.Create('[', "2026-07-15T10:00:00+02:00", "2026-07-15T09:30:00", ']'), Throws.TypeOf<InvalidOperationException>());
        });
    }

    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I[-INF, #\"2026-07-15T08:00:00Z\"])")]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I[#\"2026-07-15T08:00:00Z\", +INF])")]
    public void Expression_OffsetIntervalsSupportInfinity(string expression)
        => Assert.That(TestExpression.Create(expression).Evaluate(null), Is.True);

    [Test]
    public void Expression_OffsetIntervalsRejectMixedBounds()
        => Assert.That(() => TestExpression.Create("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I[#\"2026-07-15T08:00:00Z\", #\"2026-07-15T10:00:00\"])").Evaluate(null), Throws.Exception);

    [Conformance]
    public void IsContainedIn_Valid_DateTime(string? value, bool expected)
        => Assert.That(new ContainedIn(
            () => new Interval<DateTime>(
                new DateTime(2022, 11, 20)
                , new DateTime(2022, 11, 24)
                , IntervalType.Open
                , IntervalType.Closed)
            ).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void IsContainedIn_Valid_Date(string value, bool expected)
        => Assert.That(new ContainedIn(
            () => new Interval<DateTime>(
                new DateTime(2022, 11, 20)
                , new DateTime(2022, 11, 24)
                , IntervalType.Open
                , IntervalType.Closed)
            ).Evaluate(DateOnly.Parse(value)), Is.EqualTo(expected));
}
