using Expressif.Bindings;

namespace Expressif.Library.Record;

/// <summary>Groups records by all non-selected fields and collects non-null selected values in source order.</summary>
[Function(prefix: "")]
[Scope("record")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class ImplodeInner : StructuralImplode
{
    /// <param name="selector">A direct field selector identifying the field whose values are collected.</param>
    public ImplodeInner([AcceptedExpressionShape(AcceptedExpressionShape.DirectFieldSelector)] NamedFieldSelector selector)
        : base(selector, ignoreNull: true) { }
}
