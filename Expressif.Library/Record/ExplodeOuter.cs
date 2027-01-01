using Expressif.Bindings;

namespace Expressif.Library.Record;

/// <summary>Emits one record per selected collection element, preserving parents with empty or null fields.</summary>
[Function(prefix: "")]
[Scope("record")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class ExplodeOuter : Explode
{
    /// <param name="selector">A direct field selector identifying the collection-valued field to replace.</param>
    public ExplodeOuter([AcceptedExpressionShape(AcceptedExpressionShape.DirectFieldSelector)] NamedFieldSelector selector)
        : base(selector, preserveParent: true) { }
}
