using System.Collections;
using Expressif.Functions;
using Expressif.Predicates;

namespace Expressif.Library.Array.Selection;

/// <summary>
/// Returns the last element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array/selection")]
[ArrayEvaluation(ArrayEvaluationBehavior.Reducing)]
public sealed class LastMatch : BaseArrayFunction<object>
{
    private Func<IPredicate> Predicate { get; }

    /// <param name="predicate">The condition an element must satisfy.</param>
    public LastMatch([ArgumentRole(ArgumentRole.Predicate)] [ProviderLifetime(ProviderLifetime.FreshPerRequest)] Func<IPredicate> predicate)
        => Predicate = predicate;

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var predicate = Predicate();
        object? result = null;
        foreach (var item in enumerable)
        {
            if (!predicate.Evaluate(item))
                continue;

            result = item;
        }

        return result;
    }
}
