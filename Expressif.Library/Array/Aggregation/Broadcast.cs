using System;
using System.Collections;
using Expressif.Functions.Accumulation;
using Expressif.Functions;

namespace Expressif.Library.Array.Aggregation;

/// <summary>
/// Executes an accumulator once over the full input enumerable, then returns
/// the final accumulated value repeated once for each input element.
/// Returns `null` when the input is not an enumerable or is a string.
/// </summary>
[Function]
[Scope("array/aggregation")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public class Broadcast : BaseArrayFunction
{
    public Func<IIncrementalAggregation> Aggregation { get; }

    /// <param name="accumulator">Provider for the incremental aggregation used by each broadcast execution.</param>
    public Broadcast(Func<IIncrementalAggregation> accumulator)
        => Aggregation = accumulator;

    /// <param name="accumulator">
    /// Accumulator name (`count`, `sum`, `min`, `max`, `first`, `last`).
    /// </param>
    public Broadcast(Func<string> accumulator)
        : this(() => AccumulatorFactory.Instantiate(accumulator.Invoke())) { }

    /// <param name="accumulator">Accumulator name (`count`, `sum`, `min`, `max`, `first`, `last`, ...).</param>
    public Broadcast(string accumulator)
        : this(() => AccumulatorFactory.Instantiate(accumulator)) { }

    protected override object? EvaluateArray(IEnumerable enumerable)
        => EvaluationRuntime.CaptureDeferredResult(Enumerate(enumerable));

    private IEnumerable<object?> Enumerate(IEnumerable enumerable)
    {
        var session = Aggregation.Invoke().CreateSession();

        var count = 0;
        foreach (var item in enumerable)
        {
            session.Add(item);
            count++;
        }

        if (count == 0)
            yield break;

        var finalValue = session.Snapshot();
        for (var index = 0; index < count; index++)
            yield return finalValue;
    }
}
