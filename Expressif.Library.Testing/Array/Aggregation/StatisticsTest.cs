using System;
using System.Collections;
using Expressif.Library.Array.Aggregation;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Array.Aggregation;

public class StatisticsTest
{
    [Conformance]
    public void Average_Numeric(string value, string? expected)
        => Verify("average", new AverageAccumulator(), value, expected);

    [Conformance]
    public void Median_Numeric(string value, string? expected)
        => Verify("median", new MedianAccumulator(), value, expected);

    private static void Verify(string name, BaseArrayAggregation aggregation, string value, string? expected)
    {
        var session = aggregation.CreateSession();
        foreach (var item in (IEnumerable)TestExpression.CreateClosed(value).Evaluate(null)!)
            session.Add(item);

        var result = expected is null ? null : TestExpression.CreateClosed(expected).Evaluate(null);
        Assert.That(session.Snapshot(), Is.EqualTo(result));
        Assert.That(TestExpression.CreateClosed($"{value} | fold({name})").Evaluate(null), Is.EqualTo(result));
    }

    [TestCase("average")]
    [TestCase("median")]
    public void CreateSession_ResetsStateWithoutAffectingEarlierSessions(string name)
    {
        BaseArrayAggregation aggregation = name == "average" ? new AverageAccumulator() : new MedianAccumulator();
        var first = aggregation.CreateSession();
        first.Add(-2L);
        first.Add("1");
        Assert.That(first.Snapshot(), Is.TypeOf<decimal>().And.EqualTo(-0.5m));

        var second = aggregation.CreateSession();
        Assert.That(second.Snapshot(), Is.Null);
        second.Add(7.5m);
        Assert.Throws<InvalidCastException>(() => first.Add("invalid"));
        Assert.That(first.Snapshot(), Is.EqualTo(-0.5m));
        first.Add(true);
        Assert.That(first.Snapshot(), Is.EqualTo(name == "average" ? 0m : 1m));
        Assert.That(second.Snapshot(), Is.EqualTo(7.5m));
    }

    [TestCase("average", 4)]
    [TestCase("median", 2)]
    public void Scan_SnapshotsEveryPrefix(string name, int third)
    {
        var result = TestExpression.CreateClosed($"{{8, 2, 2, 6}} | scan({name})").Evaluate(null);
        Assert.That(result, Is.EqualTo(new decimal[] { 8, 5, third, name == "average" ? 4.5m : 4m }));
    }

    [Test]
    public void Average_OverflowLeavesSumAndCountUnchanged()
    {
        var session = new AverageAccumulator().CreateSession();
        session.Add(decimal.MaxValue);
        Assert.Throws<OverflowException>(() => session.Add(1));
        Assert.That(session.Snapshot(), Is.EqualTo(decimal.MaxValue));
        session.Add(decimal.MinValue);
        Assert.That(session.Snapshot(), Is.EqualTo(0m));
    }

    [Test]
    public void Median_TinyMidpointRoundsToEven()
    {
        var session = new MedianAccumulator().CreateSession();
        session.Add(1e-28m);
        session.Add(2e-28m);
        Assert.That(session.Snapshot(), Is.EqualTo(2e-28m));
    }

    [Test]
    public void Median_ExtremeValuesAvoidIntermediateOverflow()
    {
        var session = new MedianAccumulator().CreateSession();
        session.Add(decimal.MaxValue);
        session.Add(decimal.MaxValue - 2);
        Assert.That(session.Snapshot(), Is.EqualTo(decimal.MaxValue - 1));
        session.Add(decimal.MinValue);
        session.Add(decimal.MinValue + 2);
        Assert.That(session.Snapshot(), Is.EqualTo(0m));
    }
}
