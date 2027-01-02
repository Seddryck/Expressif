using System.Collections;

namespace Expressif.Library.Array.Combination;

public abstract class BaseOuterJoin : BaseArrayFunction<IEnumerable>
{
    private readonly Func<object?> right;
    private readonly Func<object?, object?> leftKey;
    private readonly Func<object?, object?>? rightKey;
    private readonly bool preserveLeft;
    private readonly bool preserveRight;

    protected BaseOuterJoin(Func<object?> right, Func<object?, object?> leftKey, Func<object?, object?>? rightKey, bool preserveLeft, bool preserveRight)
        => (this.right, this.leftKey, this.rightKey, this.preserveLeft, this.preserveRight) = (right, leftKey, rightKey, preserveLeft, preserveRight);

    protected override object? EvaluateArray(IEnumerable enumerable)
        => JoinRows.Evaluate(enumerable, right(), leftKey, rightKey ?? leftKey, preserveLeft, preserveRight);
}

/// <summary>Emits every matching pair and preserves unmatched left values with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null.</summary>
[Function(prefix: "")]
[Scope("array/combination")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public sealed class JoinLeft : BaseOuterJoin
{
    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    public JoinLeft(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey)
        : base(right, leftKey, null, true, false) { }

    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    /// <param name="rightKey">Selects the key of each right array value; when omitted, the left-key expression is reused. It is unnecessary for a grouping or dictionary.</param>
    public JoinLeft(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? rightKey = null)
        : base(right, leftKey, rightKey, true, false) { }
}

/// <summary>Emits every matching pair and preserves unmatched right values with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null.</summary>
[Function(prefix: "")]
[Scope("array/combination")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public sealed class JoinRight : BaseOuterJoin
{
    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    public JoinRight(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey)
        : base(right, leftKey, null, false, true) { }

    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    /// <param name="rightKey">Selects the key of each right array value; when omitted, the left-key expression is reused. It is unnecessary for a grouping or dictionary.</param>
    public JoinRight(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? rightKey = null)
        : base(right, leftKey, rightKey, false, true) { }
}

/// <summary>Emits every matching pair and preserves unmatched values from both sides with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null.</summary>
[Function(prefix: "")]
[Scope("array/combination")]
[ArrayEvaluation(ArrayEvaluationBehavior.Buffering)]
public sealed class JoinFull : BaseOuterJoin
{
    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    public JoinFull(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey)
        : base(right, leftKey, null, true, true) { }

    /// <param name="right">The array, grouping, or dictionary supplying matching right-hand values.</param>
    /// <param name="leftKey">Selects the lookup key of each left value.</param>
    /// <param name="rightKey">Selects the key of each right array value; when omitted, the left-key expression is reused. It is unnecessary for a grouping or dictionary.</param>
    public JoinFull(
        [ArgumentEvaluation(ArgumentEvaluationMode.Ambient)] Func<object?> right,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] Func<object?, object?> leftKey,
        [ArgumentEvaluation(ArgumentEvaluationMode.Nested)] [ArgumentOmission(ArgumentOmissionMode.Absent)] Func<object?, object?>? rightKey = null)
        : base(right, leftKey, rightKey, true, true) { }
}
