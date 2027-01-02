using Expressif.Predicates;
using System;
using System.Collections.Generic;

namespace Expressif.Library.Array;

/// <summary>
/// Generates an array by repeatedly transforming a seed while a condition is satisfied.
/// </summary>
[Function(prefix: "", aliases: ["generate"])]
[ArrayEvaluation(ArrayEvaluationBehavior.Streaming)]
public class Generate : IFunction<object?, IEnumerable<object?>>
{
    public Func<IPredicate> While { get; }
    public Func<IFunction> Next { get; }
    public Func<IFunction>? Result { get; }

    /// <param name="while">Specifies the predicate that determines whether the current seed is included.</param>
    /// <param name="next">Specifies the expression that produces the next seed.</param>
    public Generate(
        [ArgumentRole(ArgumentRole.Predicate)] Func<IPredicate> @while,
        [ArgumentRole(ArgumentRole.Transformation)] Func<IFunction> next)
        : this(@while, next, null) { }

    /// <param name="while">Specifies the predicate that determines whether the current seed is included.</param>
    /// <param name="next">Specifies the expression that produces the next seed.</param>
    /// <param name="result">Specifies the expression that produces the value appended for the current seed.</param>
    public Generate(
        [ArgumentRole(ArgumentRole.Predicate)] Func<IPredicate> @while,
        [ArgumentRole(ArgumentRole.Transformation)] Func<IFunction> next,
        [ArgumentRole(ArgumentRole.Transformation)] Func<IFunction>? result)
        => (While, Next, Result) = (@while, next, result);

    public IEnumerable<object?> Evaluate(object? value)
        => (IEnumerable<object?>)EvaluationRuntime.CaptureDeferredResult(Enumerate(value))!;

    private IEnumerable<object?> Enumerate(object? value)
    {
        var condition = While.Invoke();
        var next = Next.Invoke();
        var result = Result?.Invoke();
        var seed = value;

        while (condition.Evaluate(seed))
        {
            yield return result is null ? seed : EvaluateNested(result, seed);
            seed = EvaluateNested(next, seed);
        }
    }

    object? IFunction.Evaluate(object? value) => Evaluate(value);

    private static object? EvaluateNested(IFunction expression, object? value)
    {
        return EvaluationRuntime.EvaluateNested(expression, value);
    }
}
