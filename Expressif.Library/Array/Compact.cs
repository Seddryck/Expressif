using System.Collections;

namespace Expressif.Library.Array;

/// <summary>
/// Removes null elements while preserving the order and duplicates of the remaining elements. Returns `#null` for null or unsupported input.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class Compact : BaseArrayFunction
{
    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var isNull = new Special.Null();
        return enumerable.Cast<object?>().Where(item => !isNull.Evaluate(item)).ToArray();
    }
}
