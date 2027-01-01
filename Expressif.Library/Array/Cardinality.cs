using System.Collections;

namespace Expressif.Library.Array;

/// <summary>
/// Returns the number of elements in the input array.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array")]
[ArrayEvaluation(ArrayEvaluationBehavior.Reducing)]
public sealed class Cardinality : BaseArrayFunction<int>
{
    protected override object EvaluateArray(IEnumerable enumerable)
        => enumerable.Cast<object?>().Count();
}
