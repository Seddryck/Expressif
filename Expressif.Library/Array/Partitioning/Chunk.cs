using System;
using System.Collections;
using System.Collections.Generic;

namespace Expressif.Library.Array.Partitioning;

/// <summary>
/// Splits an array into consecutive, non-overlapping chunks of at most the specified size, preserving a final partial chunk. It resembles a count-based tumbling window but, unlike general sliding or hopping windows, has no separate step and always keeps the final partial chunk. It does not group items by inactivity or time. Returns `null` when the input cannot be evaluated.
/// </summary>
[Function(prefix: "", aliases: ["chunk"])]
[Scope("array/partitioning")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public class Chunk : BaseArrayFunction
{
    public Func<int> Size { get; }

    /// <param name="size">The strictly positive number of items in each chunk.</param>
    public Chunk(Func<int> size)
        => Size = size;

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var size = Size.Invoke();
        if (size <= 0)
            return null;

        return enumerable.Cast<object?>().Chunk(size);
    }
}
