using System.Collections;
using Expressif.Values;

namespace Expressif.Library.Array.Combination;

/// <summary>Emits a pair for every matching left and right value, omitting left values without a match. Array right-hand values are grouped by key before lookup.</summary>
[Function(prefix: "")]
[Scope("array/combination")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public sealed class Join : BaseArrayFunction<IEnumerable>
{
    private readonly Func<object?> right;
    private readonly Func<object?, object?> leftKey;
    private readonly Func<object?, object?>? rightKey;

    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    public Join(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey)
        : this(right, leftKey, null) { }

    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    /// <param name="rightKey">Selects the key of each right array value; when omitted, the left-key expression is reused. It is unnecessary for a grouping or dictionary.</param>
    public Join(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? rightKey = null)
        => (this.right, this.leftKey, this.rightKey) = (right, leftKey, rightKey);

    protected override object? EvaluateArray(IEnumerable enumerable)
        => JoinRows.Evaluate(enumerable, right(), leftKey, rightKey ?? leftKey, false, false);
}

internal static class JoinRows
{
    internal static object? Evaluate(IEnumerable left, object? right, Func<object?, object?> leftKey,
        Func<object?, object?> rightKey, bool preserveLeft, bool preserveRight)
    {
        IEnumerable<PairValue>? entries = right switch
        {
            GroupingValue groups => groups.SelectMany(group => group.Values.Select(value => new PairValue(group.Key, value))),
            DictionaryValue dictionary => dictionary,
            _ when AggregationEnumerable.TryGetEnumerable(right, out var values)
                => values!.Cast<object?>().Select(value => new PairValue(rightKey(value), value)),
            _ => null,
        };
        return entries is null ? null : EvaluationRuntime.CaptureDeferredResult(
            Enumerate(left, entries, leftKey, preserveLeft, preserveRight));
    }

    private static IEnumerable<PairValue> Enumerate(IEnumerable left, IEnumerable<PairValue> entries,
        Func<object?, object?> leftKey, bool preserveLeft, bool preserveRight)
    {
        // Only right/full joins need the original interleaving of unmatched keys.
        var ordered = preserveRight ? entries.ToArray() : null;
        var lookup = (ordered ?? entries).ToLookup(pair => pair.Key, pair => pair.Value, StructuralValueComparer.Instance);
        var matched = preserveRight ? new HashSet<object?>(StructuralValueComparer.Instance) : null;

        foreach (var row in left)
        {
            var key = leftKey(row);
            if (lookup.Contains(key))
            {
                matched?.Add(key);
                foreach (var value in lookup[key])
                    yield return new PairValue(row, value);
            }
            else if (preserveLeft)
            {
                yield return new PairValue(row, null);
            }
        }

        if (ordered is null)
            yield break;

        foreach (var entry in ordered)
        {
            if (!matched!.Contains(entry.Key))
                yield return new PairValue(null, entry.Value);
        }
    }
}
