using System.Collections;
using Expressif.Functions;
using Expressif.Predicates;

namespace Expressif.Library.Array.Selection;

/// <summary>
/// Returns the only element that satisfies the predicate. Returns `#null` unless exactly one element matches or for null or unsupported input.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array/selection")]
[ArrayEvaluation(ArrayEvaluationBehavior.Reducing)]
public sealed class SingleMatch : BaseArrayFunction<object>
{
    private Func<IPredicate> Predicate { get; }

    /// <param name="predicate">The condition an element must satisfy.</param>
    public SingleMatch([ArgumentRole(ArgumentRole.Predicate)] [ProviderLifetime(ProviderLifetime.FreshPerRequest)] Func<IPredicate> predicate)
        => Predicate = predicate;

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var predicate = Predicate();
        object? result = null;
        var found = false;
        foreach (var item in enumerable)
        {
            if (!predicate.Evaluate(item))
                continue;

            result = found ? null : item;
            found = true;
        }

        return result;
    }
}
