using System.Collections;
using Expressif.Functions;
using Expressif.Functions.Accumulation;

namespace Expressif.Library.Array.Aggregation;

/// <summary>
/// Folds each trailing frame independently and returns one result per input element in source order. Each frame ends at the current element and uses the available prefix until it reaches the requested size.
/// </summary>
[Function(prefix: "")]
[Scope("array/aggregation")]
public sealed class Rolling : BaseArrayFunction
{
    private readonly Func<int> size;
    private readonly Fold fold;

    /// <param name="size">The maximum number of elements in a frame. Zero, negative and fractional sizes raise a validation error.</param>
    /// <param name="accumulator">The accumulator expression accepted by `fold`.</param>
    public Rolling(Func<int> size, Func<IIncrementalAggregation> accumulator)
        => (this.size, fold) = (size, new Fold(accumulator));

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        if (enumerable is null or string)
            return null;

        var width = GetSize();
        var frame = new Queue<object?>();
        var output = new List<object?>();
        foreach (var item in enumerable)
        {
            if (frame.Count == width)
                frame.Dequeue();
            frame.Enqueue(item);
            output.Add(fold.Evaluate(frame));
        }
        return output.ToArray();
    }

    private int GetSize()
    {
        const string message = "The size of a rolling frame must be a positive integer.";
        try
        {
            var width = size();
            return width > 0 ? width : throw new StructuralValidationException(message);
        }
        catch (InvalidCastException)
        {
            throw new StructuralValidationException(message);
        }
    }
}
