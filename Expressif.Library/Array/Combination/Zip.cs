using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Expressif.Library.Array.Combination;

[Scope("array/combination")]
public abstract class BaseZipFunction : BaseArrayFunction
{
    protected Func<IEnumerable?> Array { get; }

    protected BaseZipFunction(Func<IEnumerable?> array)
        => Array = array;

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        return AggregationEnumerable.TryGetEnumerable(Array(), out var array)
            ? EvaluateZip(enumerable, array!)
            : null;
    }

    protected abstract object? EvaluateZip(IEnumerable left, IEnumerable right);

    protected static IEnumerator GetEnumerator(IEnumerable source)
        => source.GetEnumerator();

    protected static void Dispose(IEnumerator enumerator)
        => (enumerator as IDisposable)?.Dispose();
}

/// <summary>
/// Combines corresponding values from the input array and a second array into two-element tuples, stopping when either array is exhausted. Returns `null` when either value cannot be evaluated as an array.
/// </summary>
[Function(prefix: "")]
[ArrayEvaluation(ArrayEvaluationBehavior.Streaming)]
public sealed class Zip : BaseZipFunction
{
    /// <param name="array">Specifies the second array whose values form the second element of each tuple.</param>
    public Zip(Func<IEnumerable?> array)
        : base(array) { }

    protected override object EvaluateZip(IEnumerable left, IEnumerable right)
        => Enumerate(left, right);

    private static IEnumerable<Expressif.Values.TupleValue> Enumerate(IEnumerable left, IEnumerable right)
    {
        using var leftEnumerator = left.Cast<object?>().GetEnumerator();
        using var rightEnumerator = right.Cast<object?>().GetEnumerator();

        // Stop before advancing the pipeline when the argument has no more values.
        while (rightEnumerator.MoveNext() && leftEnumerator.MoveNext())
            yield return new Expressif.Values.TupleValue(leftEnumerator.Current, rightEnumerator.Current);
    }
}

/// <summary>
/// Combines values from two arrays into two-element tuples until the longer array is exhausted, cycling each non-empty shorter array from its beginning. Returns an empty array when both inputs are empty and `null` when exactly one input is empty or either value cannot be evaluated as an array.
/// </summary>
[Function(prefix: "")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class ZipCycle : BaseZipFunction
{
    /// <param name="array">Specifies the second array whose values form the second element of each tuple.</param>
    public ZipCycle(Func<object?[]> array)
        : base(array) { }

    protected override object? EvaluateZip(IEnumerable left, IEnumerable right)
    {
        var leftValues = left.Cast<object?>().ToArray();
        var rightValues = right.Cast<object?>().ToArray();
        if (leftValues.Length == 0 && rightValues.Length == 0)
            return System.Array.Empty<Expressif.Values.TupleValue>();
        if (leftValues.Length == 0 || rightValues.Length == 0)
            return null;

        return Enumerable.Range(0, Math.Max(leftValues.Length, rightValues.Length))
            .Select(index => new Expressif.Values.TupleValue(
                leftValues[index % leftValues.Length],
                rightValues[index % rightValues.Length]))
            .ToArray();
    }
}

/// <summary>
/// Combines corresponding values from the input array and a second array into two-element tuples until both arrays are exhausted, using `null` for a missing value. Returns `null` when either value cannot be evaluated as an array.
/// </summary>
[Function(prefix: "")]
[ArrayEvaluation(ArrayEvaluationBehavior.Streaming)]
public sealed class ZipPadded : BaseZipFunction
{
    /// <param name="array">Specifies the second array whose values form the second element of each tuple.</param>
    public ZipPadded(Func<IEnumerable?> array)
        : base(array) { }

    protected override object EvaluateZip(IEnumerable left, IEnumerable right)
        => Enumerate(left, right);

    private static IEnumerable<Expressif.Values.TupleValue> Enumerate(IEnumerable left, IEnumerable right)
    {
        using var leftEnumerator = left.Cast<object?>().GetEnumerator();
        using var rightEnumerator = right.Cast<object?>().GetEnumerator();

        var hasLeft = true;
        var hasRight = true;
        while (true)
        {
            hasLeft = hasLeft && leftEnumerator.MoveNext();
            hasRight = hasRight && rightEnumerator.MoveNext();
            if (!hasLeft && !hasRight)
                yield break;

            yield return new Expressif.Values.TupleValue(
                hasLeft ? leftEnumerator.Current : null,
                hasRight ? rightEnumerator.Current : null);
        }
    }
}

/// <summary>
/// Combines corresponding values from equally sized input and parameter arrays into two-element tuples. Returns `null` when the arrays have different lengths or either value cannot be evaluated as an array.
/// </summary>
[Function(prefix: "")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class ZipStrict : BaseZipFunction
{
    /// <param name="array">Specifies the equally sized second array whose values form the second element of each tuple.</param>
    public ZipStrict(Func<object?[]> array)
        : base(array) { }

    protected override object? EvaluateZip(IEnumerable left, IEnumerable right)
    {
        var leftValues = left.Cast<object?>().ToArray();
        var rightValues = right.Cast<object?>().ToArray();
        return leftValues.Length != rightValues.Length
            ? null
            : leftValues.Zip(
                rightValues,
                (leftValue, rightValue) => new Expressif.Values.TupleValue(leftValue, rightValue))
                .ToArray();
    }
}
