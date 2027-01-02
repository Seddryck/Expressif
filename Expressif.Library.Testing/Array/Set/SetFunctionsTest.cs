using Expressif.Library.Array.Aggregation;
using Expressif.Library.Array.Combination;
using Expressif.Library.Array.Grouping;
using Expressif.Library.Array.Partitioning;
using Expressif.Library.Array.Selection;
using Expressif.Library.Array.Sequencing;
using Expressif.Library.Array.Set;
using Expressif.Library.Array;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Array.Set;

[TestFixture]
public class DistinctTest
{
    [Test]
    public void Evaluate_NestedValues_UsesStructuralEquality()
    {
        object?[] input = [new[] { 1 }, new[] { 1 }, new[] { 2 }, null, null];
        object?[] other = [new[] { 2 }, new[] { 3 }, null];
        Assert.That(new Distinct().Evaluate(input), Is.EqualTo(new object?[] { new[] { 1 }, new[] { 2 }, null }));
        Assert.That(new Union(() => other).Evaluate(input), Is.EqualTo(new object?[] { new[] { 1 }, new[] { 2 }, null, new[] { 3 } }));
        Assert.That(new Difference(() => other).Evaluate(input), Is.EqualTo(new[] { new[] { 1 } }));
        Assert.That(new Intersection(() => other).Evaluate(input), Is.EqualTo(new object?[] { new[] { 2 }, null }));
        Assert.That(new Complement(() => other).Evaluate(input), Is.EqualTo(new[] { new[] { 3 } }));
    }

    [Conformance]
    public void Distinct_Valid(object? value, object? expected)
        => Assert.That(new Distinct().Evaluate(value), Is.EqualTo(expected));
}

[TestFixture]
public class DifferenceTest
{
    [Conformance]
    public void Difference_Valid_Array(object? value, object?[] array, object? expected)
        => Assert.That(new Difference(() => array).Evaluate(value), Is.EqualTo(expected));
}

[TestFixture]
public class SymmetricDifferenceTest
{
    [TestCase(true)]
    [TestCase(false)]
    public void Evaluate_ForwardOnlySource_EnumeratesOnce(bool rejectReplay)
    {
        var passes = 0;
        var disposed = false;
        IEnumerable<int> Source()
        {
            if (++passes > 1)
            {
                if (rejectReplay)
                    throw new InvalidOperationException();
                yield break;
            }

            try
            {
                yield return 1;
                yield return 2;
            }
            finally
            {
                disposed = true;
            }
        }

        var result = new SymmetricDifference(() => [2, 3]).Evaluate(Source());
        Assert.That(result, Is.EqualTo(new[] { 1, 3 }));
        Assert.That(passes, Is.EqualTo(1));
        Assert.That(disposed, Is.True);
    }

    [Test]
    public void Evaluate_StructuralDuplicates_PreservesExclusiveEncounterOrder()
    {
        object?[] left = [null, 2, new[] { 1 }, 2, 4];
        var function = new SymmetricDifference(() => [new[] { 1 }, 3, null, 3, 5]);
        Assert.That(function.Evaluate(left), Is.EqualTo(new[] { 2, 4, 3, 5 }));
        Assert.That(function.Evaluate(left.Where(_ => true)), Is.EqualTo(function.Evaluate(left)));
        Assert.That(new SymmetricDifference(() => null!).Evaluate(left), Is.Null);
    }

    [Conformance]
    public void SymmetricDifference_Valid_Array(object? value, object?[] array, object? expected)
        => Assert.That(new SymmetricDifference(() => array).Evaluate(value), Is.EqualTo(expected));
}

[TestFixture]
public class ComplementTest
{
    [Conformance]
    public void Complement_Valid_Array(object? value, object?[] array, object? expected)
        => Assert.That(new Complement(() => array).Evaluate(value), Is.EqualTo(expected));
}

[TestFixture]
public class IntersectionTest
{
    [Conformance]
    public void Intersection_Valid_Array(object? value, object?[] array, object? expected)
        => Assert.That(new Intersection(() => array).Evaluate(value), Is.EqualTo(expected));
}

[TestFixture]
public class UnionTest
{
    [Conformance]
    public void Union_Valid_Array(object? value, object?[] array, object? expected)
        => Assert.That(new Union(() => array).Evaluate(value), Is.EqualTo(expected));
}
