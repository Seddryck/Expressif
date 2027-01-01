using System.Collections;

namespace Expressif.Library.Array;

/// <summary>
/// Returns a new array with the selected positions replaced by the same value. Returns `#null` for negative bounds or null or unsupported input.
/// </summary>
[Function(prefix: "", aliases: [])]
[Scope("array")]
[ArrayEvaluation(ArrayEvaluationBehavior.Materializing)]
public sealed class Fill : BaseArrayFunction
{
    private Func<object?> Value { get; }
    private Func<int>? Start { get; }
    private Func<int>? Length { get; }

    /// <param name="value">The replacement for every selected position.</param>
    public Fill(Func<object?> value)
        => Value = value;

    /// <param name="value">The replacement for every selected position.</param>
    /// <param name="start">The zero-based first position to replace. Defaults to zero.</param>
    public Fill(Func<object?> value, Func<int> start)
        : this(value) => Start = start;

    /// <param name="value">The replacement for every selected position.</param>
    /// <param name="start">The zero-based first position to replace. Defaults to zero.</param>
    /// <param name="length">The maximum number of positions to replace. Omit to fill through the end.</param>
    public Fill(Func<object?> value, Func<int> start, Func<int> length)
        : this(value, start) => Length = length;

    protected override object? EvaluateArray(IEnumerable enumerable)
    {
        var value = Value();
        var start = Start?.Invoke() ?? 0;
        var length = Length?.Invoke();
        if (start < 0 || length < 0)
            return null;

        var result = enumerable.Cast<object?>().ToArray();
        if (start < result.Length)
            System.Array.Fill(result, value, start, Math.Min(length ?? int.MaxValue, result.Length - start));
        return result;
    }
}
