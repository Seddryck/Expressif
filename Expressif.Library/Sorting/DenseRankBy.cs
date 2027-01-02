using System.Collections;

namespace Expressif.Library.Sorting;

/// <summary>Groups array elements by their one-based dense rank using typed criteria.</summary>
[Function(prefix: "")]
[Scope("sorting")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class DenseRankBy : IFunction<IEnumerable, Values.GroupingValue>
{
    private readonly IReadOnlyList<SortByCriterion> criteria;

    /// <param name="criteria">Criteria in the form expression -&gt; :type, optionally followed by direction and null-placement modifiers.</param>
    public DenseRankBy(IEnumerable<SortByCriterion> criteria)
    {
        this.criteria = criteria?.ToArray() ?? throw new ArgumentNullException(nameof(criteria));
        if (this.criteria.Count == 0)
            throw new ArgumentException("Ranking requires at least one criterion.", nameof(criteria));
    }

    public Values.GroupingValue Evaluate(IEnumerable value)
        => new DenseRank().Evaluate(SortBy.BuildTable(value, criteria));

    object? IFunction.Evaluate(object? value)
        => value is IEnumerable enumerable && value is not string ? Evaluate(enumerable) : null;
}
