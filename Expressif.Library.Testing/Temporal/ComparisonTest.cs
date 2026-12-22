using Expressif.Library.Temporal.Calendar;
using Expressif.Library.Temporal;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Temporal;

[TestFixture]
public class ComparisonTest
{
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-same-instant(#\"2026-07-15T08:00:00Z\")", true)]
    [TestCase("#\"2026-07-15T00:30:00+02:00\" | is-before(#\"2026-07-14T23:00:00Z\")", true)]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-after(#\"2026-07-15T08:00:00\")", false)]
    [TestCase("#\"2026-07-15T10:00:00\" | is-same-instant(#\"2026-07-15T10:00:00+02:00\")", false)]
    [TestCase("#\"2026-07-15T00:00:00+02:00\" | is-on-the-day", true)]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I[#\"2026-07-15T08:00:00Z\", #\"2026-07-15T09:00:00Z\"])", true)]
    public void OffsetPredicates_CompareInstantsOrLocalComponents(string expression, bool expected)
        => Assert.That(TestExpression.Create(expression).Evaluate(null), Is.EqualTo(expected));

    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-after-or-same-instant(#\"2026-07-15T08:00:00Z\")", true)]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-before-or-same-instant(#\"2026-07-15T08:00:00Z\")", true)]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I[#\"2026-07-15T08:00:00Z\", #\"2026-07-15T09:00:00Z\"))", true)]
    [TestCase("#\"2026-07-15T10:00:00+02:00\" | is-contained-in(I(#\"2026-07-15T08:00:00Z\", #\"2026-07-15T09:00:00Z\"])", false)]
    [TestCase("#\"2024-01-01T00:00:00+02:00\" | is-leap-year", true)]
    public void OffsetPredicates_CompareBoundaryAndCalendarValues(string expression, bool expected)
        => Assert.That(TestExpression.Create(expression).Evaluate(null), Is.EqualTo(expected));

    [Test]
    public void OffsetComparisons_MixedSortAndExtremaRejectImplicitConversion()
    {
        var datetime = new DateTime(2026, 7, 15, 10, 0, 0);
        var offset = new DateTimeOffset(datetime, TimeSpan.FromHours(2));
        Assert.Multiple(() =>
        {
            Assert.That(() => TestExpression.Create("sort-by(neutral -> :datetimeoffset)").Evaluate(new object[] { datetime, offset }), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => TestExpression.Create("sort-by(neutral -> :datetime)").Evaluate(new object[] { datetime, offset }), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => TestExpression.Create("min").Evaluate(new object[] { 1, offset }), Throws.TypeOf<InvalidCastException>());
            Assert.That(() => TestExpression.Create("min").Evaluate(new object[] { offset, 1 }), Throws.TypeOf<InvalidCastException>());
            Assert.That(() => TestExpression.Create("max").Evaluate(new object[] { 1, offset }), Throws.TypeOf<InvalidCastException>());
            Assert.That(() => TestExpression.Create("max").Evaluate(new object[] { offset, 1 }), Throws.TypeOf<InvalidCastException>());
            Assert.That(TestExpression.Create("compare(#\"2026-07-15T08:00:00Z\", :datetimeoffset)").Evaluate(offset), Is.EqualTo(Expressif.Values.OrderingValue.Equal));
            Assert.That(TestExpression.Create("compare(#\"2026-07-15T08:00:00Z\", :datetime)").Evaluate(datetime), Is.Null);
        });
    }

    [Test]
    public void OffsetValues_CompareSortAndAggregateByInstant()
    {
        var early = new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.FromHours(2));
        var equal = early.ToUniversalTime();
        var late = equal.AddMinutes(30);
        var input = new object[] { late, early, equal };
        Assert.Multiple(() =>
        {
            Assert.That(TestExpression.Create("compare-datetime(#\"2026-07-15T08:00:00Z\")").Evaluate(early), Is.EqualTo(Expressif.Values.OrderingValue.Equal));
            Assert.That(TestExpression.Create("compare-datetime(#\"2026-07-15T08:00:00\")").Evaluate(early), Is.Null);
            Assert.That(TestExpression.Create("sort-by(neutral -> :datetimeoffset)").Evaluate(input), Is.EqualTo(new object[] { early, equal, late }));
            Assert.That(TestExpression.Create("min").Evaluate(input), Is.EqualTo(early));
            Assert.That(TestExpression.Create("max").Evaluate(input), Is.EqualTo(late));
            Assert.That(new Expressif.Values.TupleValue(early).Equals(new Expressif.Values.TupleValue(equal)), Is.True);
            Assert.That(new Expressif.Values.TupleValue(early).GetHashCode(), Is.EqualTo(new Expressif.Values.TupleValue(equal).GetHashCode()));
        });
    }

    [Conformance]
    public void IsSameInstant_Valid_DateTime(object? value, DateTime reference, bool expected)
        => Assert.That(new SameInstant(() => reference).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void IsAfter_Valid_DateTime(object? value, DateTime reference, bool expected)
        => Assert.That(new After(() => reference).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void IsAfterOrSameInstant_Valid_DateTime(object? value, DateTime reference, bool expected)
        => Assert.That(new AfterOrSameInstant(() => reference).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void IsBefore_Valid_DateTime(object? value, DateTime reference, bool expected)
        => Assert.That(new Before(() => reference).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void IsBeforeOrSameInstant_Valid_DateTime(object? value, DateTime reference, bool expected)
        => Assert.That(new BeforeOrSameInstant(() => reference).Evaluate(value), Is.EqualTo(expected));
}
