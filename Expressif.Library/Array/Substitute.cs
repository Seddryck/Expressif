using System.Collections;
using Expressif.Values;

namespace Expressif.Library.Array;

/// <summary>
/// Replaces every element structurally equal to the match value with the same replacement. Returns `#null` for null or unsupported input.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class Substitute : BaseArrayFunction
{
    private Func<object?> Match { get; }
    private Func<object?> Value { get; }

    /// <param name="match">The value to match by structural equality.</param>
    /// <param name="value">The replacement for every match.</param>
    public Substitute(Func<object?> match, Func<object?> value)
        => (Match, Value) = (match, value);

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var match = Match();
        var value = Value();
        return enumerable.Cast<object?>()
            .Select(item => StructuralValueComparer.Instance.Equals(item, match) ? value : item)
            .ToArray();
    }
}
