using System;
using System.Collections;
using System.Collections.Generic;
using Expressif.Functions;

namespace Expressif.Library.Array;

/// <summary>
/// Lazily applies a transformation to each requested input element in order. Each visited element produces one result. Returns `null` for unsupported input.
/// </summary>
[Function(prefix: "", aliases: ["map"])]
[ArrayEvaluation(ArrayEvaluationBehavior.Streaming)]
public class Map : BaseArrayFunction
{
    public Func<IFunction> Transformation { get; }

    /// <param name="transformation">Expression creating the transformation applied to each input item.</param>
    public Map([ArgumentRole(ArgumentRole.Transformation)] [AcceptedExpressionShape(AcceptedExpressionShape.OpenExpression)] [ProviderLifetime(ProviderLifetime.FreshPerRequest)] Func<IFunction> transformation)
        => Transformation = transformation;

    protected override object? EvaluateArray(IEnumerable enumerable)
        => EvaluationRuntime.CaptureDeferredResult(Enumerate(enumerable));

    private IEnumerable<object?> Enumerate(IEnumerable source)
    {
        var transformation = Transformation.Invoke();
        foreach (var item in source)
            yield return EvaluationRuntime.EvaluateNested(transformation, item);
    }
}
