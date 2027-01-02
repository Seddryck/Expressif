using System.Collections;
using Expressif.Library.Array.Selection;

namespace Expressif.Library.Array.Sequencing;

/// <summary>
/// Returns one `T(current, frame)` tuple per source element in source order. Each frame includes the current element and the available neighbours within its partition.
/// </summary>
[Function(prefix: "")]
[Scope("array/sequencing")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class Window : BaseArrayFunction
{
    private readonly Func<int>? preceding;
    private readonly Func<int>? following;
    private readonly Func<object?, object?>? partitionBy;
    private readonly Func<object?, object?>? orderBy;

    /// <summary>Creates a window containing only the current element.</summary>
    public Window()
        : this(null, null, null, null) { }

    /// <param name="preceding">The maximum number of elements before the current element in the partition. Defaults to zero.</param>
    /// <param name="following">The maximum number of elements after the current element in the partition. Defaults to zero.</param>
    /// <param name="partitionBy">Selects the partition key. Omit to use a single partition.</param>
    /// <param name="orderBy">Selects a comparable scalar key for ascending order within each partition. Omit to retain source order.</param>
    public Window(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<int>? preceding = null,
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<int>? following = null,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? partitionBy = null,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? orderBy = null)
        => (this.preceding, this.following, this.partitionBy, this.orderBy) = (preceding, following, partitionBy, orderBy);

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        if (enumerable is null or string)
            return null;

        var before = preceding?.Invoke() ?? 0;
        var after = following?.Invoke() ?? 0;
        if (before < 0 || after < 0)
            return null;

        var source = enumerable.Cast<object?>().ToArray();
        if (partitionBy is not null || orderBy is not null)
            return EvaluatePartitions(source, before, after);

        var result = new TupleValue[source.Length];
        for (var i = 0; i < source.Length; i++)
            result[i] = Frame(source, i, before, after);
        return result;
    }

    private TupleValue[] EvaluatePartitions(object?[] source, int before, int after)
    {
        var result = new TupleValue[source.Length];
        // Capture both keys in source order before grouping or sorting changes the visit order.
        var partitions = source.Select((value, index) => (
            Index: index,
            Partition: partitionBy?.Invoke(value),
            Order: orderBy?.Invoke(value) is { } key ? ExpressionSelection.Validate(key) : null))
            .GroupBy(row => row.Partition, StructuralValueComparer.Instance);

        foreach (var partition in partitions)
        {
            var rows = orderBy is null ? partition.AsEnumerable()
                : partition.OrderBy(row => row.Order, ExpressionSelection.NullsFirstComparer);
            var positions = rows.Select(row => row.Index).ToArray();
            var values = positions.Select(index => source[index]).ToArray();
            for (var i = 0; i < positions.Length; i++)
                result[positions[i]] = Frame(values, i, before, after);
        }
        return result;
    }

    private static TupleValue Frame(object?[] values, int index, int before, int after)
    {
        var start = Math.Max(0, index - before);
        var end = index + 1 + Math.Min(after, values.Length - index - 1);
        return new TupleValue(values[index], values[start..end]);
    }
}
