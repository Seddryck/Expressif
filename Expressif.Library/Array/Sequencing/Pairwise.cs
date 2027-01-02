using System.Collections;
using System.Collections.Generic;
using Expressif.Values;

namespace Expressif.Library.Array.Sequencing;

/// <summary>
/// Returns each consecutive pair of input values as a tuple. Returns `null` when the input cannot be evaluated.
/// </summary>
[Function(prefix: "", aliases: ["pairwise"])]
[Scope("array/sequencing")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public class Pairwise : BaseArrayFunction
{
    protected override object? EvaluateArray(IEnumerable enumerable)
        => Enumerate(enumerable);

    private static IEnumerable<Expressif.Values.TupleValue> Enumerate(IEnumerable source)
    {
        var enumerator = source.GetEnumerator();
        try
        {
            if (!enumerator.MoveNext())
                yield break;

            var previous = enumerator.Current;
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                yield return new Expressif.Values.TupleValue(previous, current);
                previous = current;
            }
        }
        finally
        {
            (enumerator as System.IDisposable)?.Dispose();
        }
    }
}
