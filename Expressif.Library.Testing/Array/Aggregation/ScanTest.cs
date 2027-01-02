using Expressif.Library.Array.Aggregation;
using Expressif.Library.Array.Combination;
using Expressif.Library.Array.Grouping;
using Expressif.Library.Array.Partitioning;
using Expressif.Library.Array.Selection;
using Expressif.Library.Array.Sequencing;
using Expressif.Library.Array.Set;
using Expressif.Functions.Accumulation;
using Expressif.Library.Array;

namespace Expressif.Testing.Array.Aggregation;

public class ScanTest
{
    [Test]
    public void Evaluate_SumAccumulator_Valid()
        => Assert.That(new Scan(() => new SumAccumulator()).Evaluate(new object[] { 1, 2, 3 }), Is.EqualTo(new object?[] { 1m, 3m, 6m }));

    [Test]
    public void Evaluate_EveryAccumulator_Valid()
        => Assert.That(new Scan(() => new EveryAccumulator()).Evaluate(new object[] { true, true, false, true }), Is.EqualTo(new object[] { true, true, false, false }));

    [Test]
    public void Evaluate_AnyAccumulator_Valid()
        => Assert.That(new Scan(() => new AnyAccumulator()).Evaluate(new object[] { false, false, true, false }), Is.EqualTo(new object[] { false, false, true, true }));

    [Test]
    public void Evaluate_OutputCardinalityEqualsInputCardinality()
    {
        var input = new object[] { 1, "2", true, 4m };

        var result = ((IEnumerable<object?>)new Scan(() => new CountAccumulator()).Evaluate(input)!).ToArray();

        Assert.That(result, Is.Not.Null);
        Assert.That(result!, Has.Length.EqualTo(input.Length));
    }

    [Test]
    public void Evaluate_EmptyArray_EmptyArray()
        => Assert.That(new Scan(() => new SumAccumulator()).Evaluate(System.Array.Empty<object>()), Is.EqualTo(System.Array.Empty<object>()));

    [Test]
    public void Evaluate_NonEnumerableInput_Null()
        => Assert.That(new Scan(() => new SumAccumulator()).Evaluate(10), Is.Null);

    [Test]
    public void Evaluate_Scan_EnumeratesInputOnce()
    {
        var source = new SingleEnumerationEnumerable(new object?[] { 1, 2, 3 });
        var expression = new Scan(() => new SumAccumulator());

        var result = expression.Evaluate(source);

        Assert.That(result, Is.EqualTo(new object?[] { 1m, 3m, 6m }));
        Assert.That(source.GetEnumeratorCalls, Is.EqualTo(1));
    }

    private sealed class SingleEnumerationEnumerable : System.Collections.IEnumerable
    {
        private readonly object?[] values;
        public int GetEnumeratorCalls { get; private set; }

        public SingleEnumerationEnumerable(object?[] values)
            => this.values = values;

        public System.Collections.IEnumerator GetEnumerator()
        {
            GetEnumeratorCalls++;
            if (GetEnumeratorCalls > 1)
                throw new InvalidOperationException("Input was enumerated more than once.");
            return values.GetEnumerator();
        }
    }
}
