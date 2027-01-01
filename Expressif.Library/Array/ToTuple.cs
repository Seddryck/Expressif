using System.Collections;
using Expressif.Values;

namespace Expressif.Library.Array;

/// <summary>
/// Returns a tuple containing the input array's elements in order. Returns `null` when the input is not an array.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class ToTuple : BaseArrayFunction<TupleValue>
{
    protected override object EvaluateArray(IEnumerable enumerable)
        => new Expressif.Values.TupleValue(enumerable.Cast<object?>().ToArray());
}
