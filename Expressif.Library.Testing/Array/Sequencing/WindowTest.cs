using System.Collections;
using Expressif.Functions;
using Expressif.Library.Array.Sequencing;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array.Sequencing;

public class WindowTest
{
    [Conformance]
    public void Window_Frames(object? input, string expression, string expected)
        => Assert.That(ValueFormatter.Format(TestExpression.Create(expression).Evaluate(input)), Is.EqualTo(expected));

    [Conformance]
    public void Window_Invalid(object? input, string expression, object? expected)
        => Assert.That(TestExpression.Create(expression).Evaluate(input), Is.EqualTo(expected));

    [Test]
    public void Evaluate_ClampsLargeCountsAndPreservesNullElements()
    {
        IFunction<IEnumerable, IEnumerable?> window = new Window(() => int.MaxValue, () => int.MaxValue);
        object?[] source = [10, null, 30];
        var tuples = window.Evaluate(source)!.Cast<TupleValue>().ToArray();
        source[0] = 100;

        Assert.That(tuples, Is.EqualTo(new[]
        {
            new TupleValue(10, new object?[] { 10, null, 30 }),
            new TupleValue(null, new object?[] { 10, null, 30 }),
            new TupleValue(30, new object?[] { 10, null, 30 }),
        }));
    }

    [Test]
    public void Evaluate_KeysAreComputedOnceInSourceOrderAndTiesAreStable()
    {
        var calls = new List<string>();
        var window = new Window(
            () => { calls.Add("before"); return 1; },
            () => { calls.Add("after"); return 1; },
            value => { calls.Add($"partition {value}"); return (int)value! == 4 ? "single" : null; },
            value => { calls.Add($"order {value}"); return (int)value! == 2 ? null : 1; });

        var result = window.Evaluate(new[] { 3, 4, 2, 1 });

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(new[]
            {
                "before", "after", "partition 3", "order 3", "partition 4", "order 4",
                "partition 2", "order 2", "partition 1", "order 1",
            }));
            Assert.That(result, Is.EqualTo(new[]
            {
                new TupleValue(3, new[] { 2, 3, 1 }),
                new TupleValue(4, new[] { 4 }),
                new TupleValue(2, new[] { 2, 3 }),
                new TupleValue(1, new[] { 3, 1 }),
            }));
        });
    }

    [Test]
    public void Evaluate_StructurallyEqualKeysShareFramesAndRetainSourceObjects()
    {
        var first = new TupleValue("A", 2);
        var second = new TupleValue("A", 1);
        var window = new Window(() => 1,
            partitionBy: item => new[] { ((TupleValue)item!)[0] },
            orderBy: item => ((TupleValue)item!)[1]);

        var tuples = (TupleValue[])window.Evaluate(new[] { first, second })!;

        Assert.Multiple(() =>
        {
            Assert.That(tuples[0][0], Is.SameAs(first));
            Assert.That(tuples[0][1], Is.EqualTo(new[] { second, first }));
            Assert.That(tuples[1][0], Is.SameAs(second));
            Assert.That(tuples[1][1], Is.EqualTo(new[] { second }));
        });
    }

    [TestCase(null)]
    [TestCase(42)]
    [TestCase("plain")]
    public void Evaluate_UnsupportedInputReturnsNull(object? input)
        => Assert.That(new Window().Evaluate(input), Is.Null);

    [TestCase("$0", "{3, 1, 2}")]
    [TestCase("$1", "{{2, 3}, {1}, {1, 2}}")]
    public void Expression_OrderedWindowProjectsCurrentAndFrameInSourceOrder(string projection, string expected)
    {
        var expression = TestExpression.CreateClosed(
            $"{{3, 1, 2}} | window(order-by := @_, preceding := 1) | map({projection})");

        Assert.That(ValueFormatter.Format(expression.Evaluate(null)), Is.EqualTo(expected));
    }

    [Test]
    public void Expression_CountReadsEnclosingRecordAndSelectorsReadSourceRecords()
    {
        var expression = TestExpression.CreateClosed("""
            {size := 1, rows := {{dept := "A", n := 2}, {dept := "B", n := 3}, {dept := "A", n := 1}}}
            | .rows
            | window(order-by := .n, preceding := ^.size, partition-by := .dept)
            | map($1 | map(.n))
            """);

        Assert.That(ValueFormatter.Format(expression.Evaluate(null)), Is.EqualTo("{{1, 2}, {3}, {1}}"));
    }
}
