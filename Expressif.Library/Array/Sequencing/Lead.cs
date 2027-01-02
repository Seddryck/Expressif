using System.Collections;
using System.Collections.Generic;
using Expressif.Functions;

namespace Expressif.Library.Array.Sequencing;

/// <summary>
/// Returns the next value for each input element.
/// The last output value is <see langword="null"/> because there is no next element.
/// Preserves input cardinality (one output item per input item).
/// Returns <see langword="null"/> when the input is not an enumerable or is a string.
/// </summary>
[Function]
[Scope("array/sequencing")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public class Lead : BaseArrayFunction
{
    protected override object? EvaluateArray(IEnumerable enumerable)
        => EvaluationRuntime.CaptureDeferredResult(Enumerate(enumerable));

    private static IEnumerable<object?> Enumerate(IEnumerable enumerable)
    {
        var hasItems = false;

        foreach (var item in enumerable)
        {
            if (hasItems)
                yield return item;

            hasItems = true;
        }

        if (hasItems)
            yield return null;
    }
}
