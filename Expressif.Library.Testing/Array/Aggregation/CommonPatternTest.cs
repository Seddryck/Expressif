using Expressif.Discovery;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array.Aggregation;

[TestFixture]
public class CommonPatternTest
{
    [Conformance]
    public void CommonPattern_Values(string input, string? expected)
    {
        var result = TestExpression.CreateClosed($"{input} | common-pattern").Evaluate(null);
        Assert.That(result?.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void CreateSession_PreservesSingleTupleAndSeparatesWildcardsFromData()
    {
        var aggregation = AccumulatorFactory.Instantiate("common-pattern");
        var session = aggregation.CreateSession();
        var first = new TupleValue(null, "*", null);
        session.Add(first);
        Assert.That(session.Snapshot(), Is.SameAs(first));
        session.Add(new TupleValue(null, "*", "*"));
        var result = (TupleValue)session.Snapshot()!;
        Assert.Multiple(() =>
        {
            Assert.That(result[0], Is.Null);
            Assert.That(result[1], Is.EqualTo("*"));
            Assert.That(result[2], Is.SameAs(WildcardValue.Instance));
            Assert.That(aggregation.CreateSession().Snapshot(), Is.Null);
        });
    }

    [TestCase(null)]
    [TestCase(42)]
    public void Add_InvalidItem_Throws(object? item)
    {
        var session = AccumulatorFactory.Instantiate("common-pattern").CreateSession();
        Assert.That(() => session.Add(item), Throws.TypeOf<InvalidCastException>());
        session.Add(new TupleValue());
        Assert.That(() => session.Add(item), Throws.TypeOf<InvalidCastException>());
    }

    [TestCase("fold", "T(*, *, *)")]
    [TestCase("scan", "{T(1, 2), T(1, *), T(*, *, *)}")]
    [TestCase("broadcast", "{T(*, *, *), T(*, *, *), T(*, *, *)}")]
    public void Evaluate_Composition_PreservesSnapshots(string operation, string expected)
    {
        var result = TestExpression.CreateClosed($"{{T(1, 2), T(1, 3), T(4, 3, 5)}} | {operation}(common-pattern)").Evaluate(null);
        Assert.That(ValueFormatter.Format(result), Is.EqualTo(expected));
    }
}
