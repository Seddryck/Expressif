using System.Collections;
using Expressif.Hosting;
using Expressif.Library.Array.Combination;
using Expressif.Values;

namespace Expressif.Testing.Array;

public class LazySequenceTest
{
    private sealed class Source(params object?[] items) : IEnumerable
    {
        public int Passes { get; private set; }
        public int Reads { get; private set; }
        public bool Disposed { get; private set; }
        public bool ThrowAtEnd { get; init; }

        public IEnumerator GetEnumerator()
        {
            if (++Passes != 1)
                throw new InvalidOperationException("Replayed a single-use source.");
            return Enumerate().GetEnumerator();
        }

        private IEnumerable<object?> Enumerate()
        {
            try
            {
                foreach (var item in items)
                {
                    Reads++;
                    yield return item;
                }
                if (ThrowAtEnd)
                    throw new ArithmeticException("Read the tail.");
            }
            finally
            {
                Disposed = true;
            }
        }
    }

    private static IEnumerable<object?> Run(string text, object? input, object? other = null)
    {
        var context = EvaluationContext.CreateBuilder().AddValue("other", other).Build();
        var expression = ExpressifEnvironment.Default.CreateExpression(text).WithContext(context);
        return ((IEnumerable)expression.Evaluate(input)!).Cast<object?>();
    }

    [TestCase("filter(greater-than(1))", 2)]
    [TestCase("compact", 1)]
    [TestCase("substitute(1, 0)", 1)]
    [TestCase("fill(0)", 1)]
    [TestCase("first-elements(2)", 1)]
    [TestCase("skip-first-elements(1)", 2)]
    [TestCase("slice(1, 3)", 2)]
    [TestCase("scan(sum)", 1)]
    [TestCase("lag", 1)]
    [TestCase("lead", 2)]
    [TestCase("distinct", 1)]
    [TestCase("union({4})", 1)]
    [TestCase("difference({1})", 2)]
    [TestCase("intersection({2})", 2)]
    [TestCase("complement({4})", 3)]
    [TestCase("join({2}, @_)", 2)]
    [TestCase("join-left({2}, @_)", 1)]
    [TestCase("join-right({2}, @_)", 2)]
    [TestCase("join-full({2}, @_)", 1)]
    [TestCase("chunk(2)", 2)]
    [TestCase("skip-last-elements(1)", 2)]
    [TestCase("last-elements(1)", 3)]
    [TestCase("broadcast(sum)", 3)]
    public void FirstResult_ReadsOnlyRequiredInputAndDisposes(string text, int reads)
    {
        var source = new Source(1m, 2m, 3m);
        var result = Run(text, source);
        Assert.That(source.Passes, Is.Zero);
        var first = result.First();
        Assert.That(source.Reads, Is.EqualTo(reads));
        Assert.That(source.Disposed, Is.True);
        Assert.That(first, Is.EqualTo(Run(text, new[] { 1m, 2m, 3m }).First()));

        var failed = new Source(1m) { ThrowAtEnd = true };
        Assert.Throws<ArithmeticException>(() => Run(text, failed).ToArray());
        Assert.That(failed.Disposed, Is.True);
    }

    [TestCase("first-elements(0)")]
    [TestCase("last-elements(0)")]
    [TestCase("slice(2, 2)")]
    [TestCase("slice(2, 1)")]
    public void EmptySelection_DoesNotOpenSource(string text)
    {
        var source = new Source { ThrowAtEnd = true };
        Assert.That(Run(text, source), Is.Empty);
        Assert.That(source.Passes, Is.Zero);
    }

    [Test]
    public void FilterMapFirst_StopsAtLastRequestedMatch()
    {
        var source = new Source(1, 2, 3) { ThrowAtEnd = true };
        var result = Run("filter(greater-than(1)) | map(add(1)) | first-elements(2)", source);
        Assert.That(result.ToArray(), Is.EqualTo(new[] { 3m, 4m }));
        Assert.That(source.Disposed, Is.True);
    }

    [TestCase("flat-map(.items)")]
    [TestCase("explode(.items)")]
    [TestCase("explode-outer(.items)")]
    public void NestedExpansion_DisposesBothSources(string text)
    {
        var children = new Source(1, 2);
        var parent = new RecordValue();
        parent.Set("items", children);
        var parents = new Source(parent);
        var result = Run(text, parents);
        Assert.That(parents.Passes + children.Passes, Is.Zero);
        var item = result.First();
        Assert.That(item is RecordValue record ? record["items"] : item, Is.EqualTo(1));
        Assert.That(parents.Reads, Is.EqualTo(1));
        Assert.That(children.Reads, Is.EqualTo(1));
        Assert.That(parents.Disposed && children.Disposed, Is.True);
    }

    [Test]
    public void Unpivot_OnlyReadsFirstRecord()
    {
        var parent = new RecordValue();
        parent.Set("x", 1);
        var source = new Source(parent) { ThrowAtEnd = true };
        var result = Run("unpivot({\"x\"}, \"name\", \"value\")", source);
        Assert.That(source.Passes, Is.Zero);
        Assert.That(((RecordValue)result.First()!)["value"], Is.EqualTo(1));
        Assert.That(source.Disposed, Is.True);
    }

    [TestCase("map-over(subtract, @other)", 3)]
    [TestCase("map-with(subtract, @other)", -3)]
    public void DirectionalMap_UsesCapturedValues(string text, int expected)
    {
        var source = new Source(2, 4);
        var result = Run(text, 5, source);
        Assert.That(source.Passes, Is.Zero);
        Assert.That(result.First(), Is.EqualTo(expected));
        Assert.That(source.Reads, Is.EqualTo(1));
        Assert.That(source.Disposed, Is.True);
    }

    [Test]
    public void Generate_OnlyComputesNextSeedOnDemand()
    {
        var result = Run("generate(is-not-null, add(1))", decimal.MaxValue);
        Assert.That(result.First(), Is.EqualTo(decimal.MaxValue));
        Assert.Throws<OverflowException>(() => result.Take(2).ToArray());
    }

    [Test]
    public void Chunk_PreviousSnapshotRemainsStable()
    {
        var source = new Source(1, 2, 3, 4);
        using var chunks = Run("chunk(2)", source).GetEnumerator();
        Assert.That(chunks.MoveNext(), Is.True);
        var first = chunks.Current;
        Assert.That(chunks.MoveNext(), Is.True);
        Assert.That(first, Is.EqualTo(new[] { 1, 2 }));
        Assert.That(chunks.Current, Is.EqualTo(new[] { 3, 4 }));
    }

    [Test]
    public void ChunkWhile_InvalidDecision_DisposesSource()
    {
        var source = new Source(1, 2, 3);
        Assert.That(ExpressifEnvironment.Default.CreateExpression("chunk-while($0 | cardinality)").Evaluate(source), Is.Null);
        Assert.That(source.Reads, Is.EqualTo(2));
        Assert.That(source.Disposed, Is.True);
    }

    [TestCase("lag")]
    [TestCase("lead")]
    [TestCase("scan(sum)")]
    [TestCase("broadcast(sum)")]
    public void ReplayingResult_StartsWithFreshState(string text)
    {
        var result = Run(text, new[] { 1, 2, 3 });
        using var first = result.GetEnumerator();
        Assert.That(first.MoveNext(), Is.True);
        var replay = result.ToArray();
        Assert.That(first.Current, Is.EqualTo(replay[0]));
        Assert.That(first.MoveNext(), Is.True);
        Assert.That(first.Current, Is.EqualTo(replay[1]));
        Assert.That(result.ToArray(), Is.EqualTo(replay));
    }

    [Test]
    public void NestedFilter_RetainsCapturedVariableAcrossEvaluations()
    {
        var calls = 0;
        var context = EvaluationContext.CreateBuilder().AddProvider("limit", _ => ++calls).Build();
        var expression = ExpressifEnvironment.Default.CreateExpression("map(filter(greater-than(@limit)))").WithContext(context);
        var input = new[] { new[] { 1, 2, 3 } };
        var first = (IEnumerable<object?>)expression.Evaluate(input)!;
        var second = (IEnumerable<object?>)expression.Evaluate(input)!;
        Assert.That(second.Single(), Is.EqualTo(new[] { 3 }));
        Assert.That(first.Single(), Is.EqualTo(new[] { 2, 3 }));
        Assert.That(calls, Is.EqualTo(2));
    }

    [TestCase("join")]
    [TestCase("join-left")]
    [TestCase("join-right")]
    [TestCase("join-full")]
    public void Join_FirstResult_ConsumesRightOnceBeforeLeft(string name)
    {
        var left = new Source(1, 2);
        var right = new Source(1, 2, 1);
        var result = Run($"{name}(@other, @_)", left, right);
        Assert.That(left.Passes + right.Passes, Is.Zero);
        Assert.That(result.First(), Is.EqualTo(new PairValue(1, 1)));
        Assert.That(right.Reads, Is.EqualTo(3));
        Assert.That(left.Reads, Is.EqualTo(1));
        Assert.That(left.Disposed && right.Disposed, Is.True);
    }

    [TestCase("zip", 0)]
    [TestCase("zip-padded", 2)]
    public void Zip_EmptySecondSequence_DoesNotLosePadding(string name, int count)
    {
        var left = new Source(1, 2);
        var right = new Source();
        var result = Run($"{name}(@other)", left, right).ToArray();
        Assert.That(result.Length, Is.EqualTo(count));
        Assert.That(left.Reads, Is.EqualTo(count));
        Assert.That(right.Disposed, Is.True);
        Assert.That(result.Cast<TupleValue>().Select(pair => pair[1]), Is.All.Null);
    }

    [TestCase("zip", false)]
    [TestCase("zip", true)]
    [TestCase("zip-padded", false)]
    [TestCase("zip-padded", true)]
    public void Zip_OpensEachSourceOnceAndDisposesBoth(string name, bool bound)
    {
        IEnumerable<object?> Evaluate(Source left, Source right)
        {
            if (bound)
                return Run($"{name}(@other)", left, right);
            BaseZipFunction zip = name == "zip" ? new Zip(() => right) : new ZipPadded(() => right);
            return ((IEnumerable)zip.Evaluate(left)!).Cast<object?>();
        }

        var left = new Source(1, 2);
        var right = new Source("a", "b");
        var result = Evaluate(left, right);
        Assert.That(left.Passes + right.Passes, Is.Zero);
        Assert.That(result.First(), Is.EqualTo(new TupleValue(1, "a")));
        Assert.That(left.Reads, Is.EqualTo(1));
        Assert.That(right.Reads, Is.EqualTo(1));
        Assert.That(left.Disposed && right.Disposed, Is.True);

        foreach (var fail in new[] { false, true })
        {
            left = new Source(1, 2);
            right = new Source("a") { ThrowAtEnd = fail };
            if (fail)
                Assert.Throws<ArithmeticException>(() => Evaluate(left, right).ToArray());
            else
                Assert.That(Evaluate(left, right).Count(), Is.EqualTo(name == "zip" ? 1 : 2));
            Assert.That(left.Disposed && right.Disposed, Is.True);
        }
    }

    [TestCase("zip")]
    [TestCase("zip-padded")]
    public void Zip_AcceptsValueTypesAndPreservesArgumentContext(string name)
    {
        var record = new RecordValue();
        record.Set("left", new object?[] { null });
        record.Set("right", new[] { 1, 2 });
        var result = Run($".left | {name}(.right)", record).ToArray();
        Assert.That(result[0], Is.EqualTo(new TupleValue(null, 1)));
        Assert.That(result.Length, Is.EqualTo(name == "zip" ? 1 : 2));
        Assert.That(Run($"{name}({{1}})", new[] { 1 }).Single(), Is.EqualTo(new TupleValue(1, 1m)));
        Assert.That(ExpressifEnvironment.Default.CreateExpression($"{name}(\"abc\")").Evaluate(new[] { 1 }), Is.Null);
    }
}
