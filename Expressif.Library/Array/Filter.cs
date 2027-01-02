using System;
using System.Collections;
using System.Collections.Generic;
using Expressif.Functions;
using Expressif.Predicates;

namespace Expressif.Library.Array;

/// <summary>
/// Applies a predicate expression to each input item and returns only items
/// for which the predicate evaluates to <see langword="true"/>.
/// Returns `null` when the input is not an enumerable or is a string.
/// </summary>
[Function(prefix: "", aliases: ["filter"])]
[ArrayEvaluation(ArrayEvaluationBehavior.Streaming)]
public class Filter : BaseArrayFunction
{
    public Func<IPredicate> Predicate { get; }

    /// <param name="predicate">Expression defining the predicate applied to each input item.</param>
    public Filter([ArgumentRole(ArgumentRole.Predicate)] [ProviderLifetime(ProviderLifetime.FreshPerRequest)] Func<IPredicate> predicate)
        => Predicate = predicate;

    protected override object? EvaluateArray(IEnumerable enumerable)
        => EvaluationRuntime.CaptureDeferredResult(Enumerate(enumerable));

    private IEnumerable<object?> Enumerate(IEnumerable enumerable)
    {
        var predicate = Predicate.Invoke();
        foreach (var item in enumerable)
        {
            if (predicate.Evaluate(item))
                yield return item;
        }
    }
}
