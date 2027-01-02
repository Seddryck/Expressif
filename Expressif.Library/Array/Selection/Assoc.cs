using System.Collections;
using Expressif.Values;

namespace Expressif.Library.Array.Selection;

/// <summary>
/// Returns the first nonempty nested array whose first element structurally equals the key. Returns `#null` if no entry matches or the input is null or unsupported.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array/selection")]
[ArrayEvaluation(ArrayEvaluationBehavior.Reducing)]
public sealed class Assoc : BaseArrayFunction
{
    /// <param name="key">The value to look up.</param>
    public Assoc(Func<object?> key)
        => Key = key;

    public Func<object?> Key { get; }

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var key = Key();
        foreach (var item in enumerable)
        {
            if (item is not IEnumerable entry || item is string or IExpressifValueType or IDictionary)
                continue;

            using var candidate = entry.Cast<object?>().GetEnumerator();
            if (candidate.MoveNext() && StructuralValueComparer.Instance.Equals(candidate.Current, key))
                return entry;
        }

        return null;
    }
}
