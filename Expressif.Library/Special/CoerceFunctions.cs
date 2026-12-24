using Expressif.Values.Casters;
using Expressif.Values;

namespace Expressif.Library.Special;

[Function]
public abstract class BaseCoerceValueFunction<T> : IFunction<object?, T?>
    where T : struct
{
    private Caster Caster { get; } = new();

    public virtual T? Evaluate(object? value)
        => EvaluateTyped(value);

    protected T? EvaluateTyped<TIn>(TIn value)
        => Caster.TryCast<T>(value, out var result) ? result : null;

    object? IFunction.Evaluate(object? value) => Evaluate(value);
}

/// <summary>
/// Attempts to convert the input to a numeric value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceNumeric : BaseCoerceValueFunction<decimal>,
    IFunction<bool, decimal?>,
    IFunction<string, decimal?>,
    IFunction<OrderingValue, decimal?>
{
    public override decimal? Evaluate(object? value)
        => NumericCoercion.TryToDecimal(value, out var result) ? result : null;

    decimal? IFunction<bool, decimal?>.Evaluate(bool value) => EvaluateTyped(value);
    decimal? IFunction<string, decimal?>.Evaluate(string value) => EvaluateTyped(value);
    decimal? IFunction<OrderingValue, decimal?>.Evaluate(OrderingValue value) => value.NumericValue;
}

public sealed class CoerceNumeric<T> : Function<T, decimal?>
{
    public override decimal? Evaluate(T value)
        => NumericCoercion.TryToDecimal((object?)value, out var result) ? result : null;
}

/// <summary>
/// Attempts to convert the input to an integer value. Returns `null` when the input cannot be converted without loss.
/// </summary>
[Function]
public sealed class CoerceInt : BaseCoerceValueFunction<int>,
    IFunction<bool, int?>,
    IFunction<string, int?>,
    IFunction<OrderingValue, int?>
{
    public override int? Evaluate(object? value)
        => NumericCoercion.TryToInt(value, out var result) ? result : null;

    int? IFunction<bool, int?>.Evaluate(bool value) => EvaluateTyped(value);
    int? IFunction<string, int?>.Evaluate(string value) => EvaluateTyped(value);
    int? IFunction<OrderingValue, int?>.Evaluate(OrderingValue value) => value.NumericValue;
}

public sealed class CoerceInt<T> : Function<T, int?>
{
    public override int? Evaluate(T value)
        => NumericCoercion.TryToInt((object?)value, out var result) ? result : null;
}

/// <summary>
/// Attempts to convert a numeric input to an ordering value. Returns `null` unless the input is exactly -1, 0, or 1.
/// </summary>
public sealed class CoerceOrdering : IFunction<object?, OrderingValue?>
{
    private OrderingCaster Caster { get; } = new();

    public OrderingValue? Evaluate(object? value)
        => value is not null && Caster.TryCast(value, out var result) ? result : null;

    object? IFunction.Evaluate(object? value) => Evaluate(value);
}

public sealed class CoerceOrdering<T> : Function<T, OrderingValue?>
{
    private OrderingCaster Caster { get; } = new();

    public override OrderingValue? Evaluate(T value)
        => value is not null && Caster.TryCast(value, out var result) ? result : null;
}

/// <summary>
/// Attempts to convert the input to a text value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceText : IFunction<object?, string?>,
    IFunction<string, string?>,
    IFunction<bool, string?>,
    IFunction<DateOnly, string?>,
    IFunction<DateTime, string?>,
    IFunction<DateTimeOffset, string?>,
    IFunction<YearMonth, string?>
{
    private Caster Caster { get; } = new();

    public string? Evaluate(object? value)
        => NumericCoercion.TryToText(value, out var result) ? result : null;

    private string? EvaluateTyped<TIn>(TIn value)
        => Caster.TryCast<string>(value, out var result) ? result : null;

    object? IFunction.Evaluate(object? value) => Evaluate(value);
    string? IFunction<string, string?>.Evaluate(string value) => EvaluateTyped(value);
    string? IFunction<bool, string?>.Evaluate(bool value) => EvaluateTyped(value);
    string? IFunction<DateOnly, string?>.Evaluate(DateOnly value) => EvaluateTyped(value);
    string? IFunction<DateTime, string?>.Evaluate(DateTime value) => EvaluateTyped(value);
    string? IFunction<DateTimeOffset, string?>.Evaluate(DateTimeOffset value) => EvaluateTyped(value);
    string? IFunction<YearMonth, string?>.Evaluate(YearMonth value) => EvaluateTyped(value);
}

public sealed class CoerceText<T> : Function<T, string?>
{
    public override string? Evaluate(T value)
        => NumericCoercion.TryToText((object?)value, out var result) ? result : null;
}

/// <summary>
/// Attempts to convert the input to a boolean value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceBoolean : BaseCoerceValueFunction<bool>,
    IFunction<bool, bool?>,
    IFunction<string, bool?>
{
    public override bool? Evaluate(object? value)
        => NumericCoercion.TryToBoolean(value, out var result) ? result : null;

    bool? IFunction<bool, bool?>.Evaluate(bool value) => value;
    bool? IFunction<string, bool?>.Evaluate(string value) => EvaluateTyped(value);
}

public sealed class CoerceBoolean<T> : Function<T, bool?>
{
    public override bool? Evaluate(T value)
        => NumericCoercion.TryToBoolean((object?)value, out var result) ? result : null;
}

/// <summary>
/// Attempts to convert the input to a date value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceDate : BaseCoerceValueFunction<DateOnly>,
    IFunction<DateOnly, DateOnly?>,
    IFunction<DateTime, DateOnly?>,
    IFunction<DateTimeOffset, DateOnly?>,
    IFunction<YearMonth, DateOnly?>,
    IFunction<string, DateOnly?>
{
    DateOnly? IFunction<DateOnly, DateOnly?>.Evaluate(DateOnly value) => value;
    DateOnly? IFunction<DateTime, DateOnly?>.Evaluate(DateTime value) => EvaluateTyped(value);
    DateOnly? IFunction<DateTimeOffset, DateOnly?>.Evaluate(DateTimeOffset value) => EvaluateTyped(value);
    DateOnly? IFunction<YearMonth, DateOnly?>.Evaluate(YearMonth value) => EvaluateTyped(value);
    DateOnly? IFunction<string, DateOnly?>.Evaluate(string value) => EvaluateTyped(value);
}

/// <summary>
/// Attempts to convert the input to a time value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceTime : BaseCoerceValueFunction<TimeOnly>,
    IFunction<TimeOnly, TimeOnly?>,
    IFunction<DateOnly, TimeOnly?>,
    IFunction<DateTime, TimeOnly?>,
    IFunction<DateTimeOffset, TimeOnly?>,
    IFunction<string, TimeOnly?>
{
    TimeOnly? IFunction<TimeOnly, TimeOnly?>.Evaluate(TimeOnly value) => value;
    TimeOnly? IFunction<DateOnly, TimeOnly?>.Evaluate(DateOnly value) => EvaluateTyped(value);
    TimeOnly? IFunction<DateTime, TimeOnly?>.Evaluate(DateTime value) => EvaluateTyped(value);
    TimeOnly? IFunction<DateTimeOffset, TimeOnly?>.Evaluate(DateTimeOffset value) => EvaluateTyped(value);
    TimeOnly? IFunction<string, TimeOnly?>.Evaluate(string value) => EvaluateTyped(value);
}

/// <summary>
/// Attempts to convert the input to a date-time value. Returns `null` when the input cannot be converted.
/// </summary>
[Function]
public sealed class CoerceDateTime : BaseCoerceValueFunction<DateTime>,
    IFunction<DateTime, DateTime?>,
    IFunction<DateTimeOffset, DateTime?>,
    IFunction<DateOnly, DateTime?>,
    IFunction<YearMonth, DateTime?>,
    IFunction<string, DateTime?>
{
    public override DateTime? Evaluate(object? value) => value is DateTimeOffset offset ? offset.DateTime : base.Evaluate(value);

    DateTime? IFunction<DateTime, DateTime?>.Evaluate(DateTime value) => value;
    DateTime? IFunction<DateTimeOffset, DateTime?>.Evaluate(DateTimeOffset value) => value.DateTime;
    DateTime? IFunction<DateOnly, DateTime?>.Evaluate(DateOnly value) => EvaluateTyped(value);
    DateTime? IFunction<YearMonth, DateTime?>.Evaluate(YearMonth value) => EvaluateTyped(value);
    DateTime? IFunction<string, DateTime?>.Evaluate(string value) => EvaluateTyped(value);
}

/// <summary>Attempts to convert text with an explicit UTC offset to a datetimeoffset value. Returns null when the input cannot be converted.</summary>
[Function(aliases: ["special-to-coerce-datetimeoffset"], Name = "coerce-datetimeoffset")]
public sealed class CoerceDateTimeOffset : BaseCoerceValueFunction<DateTimeOffset>,
    IFunction<DateTimeOffset, DateTimeOffset?>,
    IFunction<string, DateTimeOffset?>
{
    DateTimeOffset? IFunction<DateTimeOffset, DateTimeOffset?>.Evaluate(DateTimeOffset value) => value;
    DateTimeOffset? IFunction<string, DateTimeOffset?>.Evaluate(string value) => EvaluateTyped(value);
}
