using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Expressif.Values;
using Expressif.Values.Casters;
using Expressif.Values.Special;

namespace Expressif.Library.Temporal;

[Predicate(prefix: "dateTime")]
public abstract class BaseDateTimePredicate : BasePredicate
{
    public override bool Evaluate(object? value)
    {
        return value switch
        {
            null => EvaluateNull(),
            DBNull => EvaluateNull(),
            DateTime dt => EvaluateDateTime(dt),
            DateTimeOffset offset => EvaluateDateTimeOffset(offset),
            DateOnly d => EvaluateDate(d),
            _ => EvaluateUncasted(value),
        };
    }
    protected virtual bool EvaluateUncasted(object value)
    {
        if (Expressif.Values.Special.Null.Instance.Equals(value))
            return EvaluateNull();

        if (new DateTimeCaster().TryCast(value, out var dt))
            return EvaluateDateTime(dt);
        return false;
    }

    protected virtual bool EvaluateDate(DateOnly date)
        => EvaluateDateTime(date.ToDateTime(TimeOnly.MinValue));

    protected abstract bool EvaluateDateTime(DateTime dt);
    protected virtual bool EvaluateDateTimeOffset(DateTimeOffset value) => EvaluateDateTime(value.DateTime);
}

public abstract class BaseDateTimePredicateReference : BaseDateTimePredicate
{
    public Func<object?> Reference { get; }

    public BaseDateTimePredicateReference(Func<object?> reference)
        => Reference = reference;

    protected override bool EvaluateDateTime(DateTime value)
    {
        var reference = Reference.Invoke();
        return reference is not DateTimeOffset && Compare(value.CompareTo(new Caster().Cast<DateTime>(reference)));
    }

    protected override bool EvaluateDateTimeOffset(DateTimeOffset value)
        => Reference.Invoke() is DateTimeOffset reference && Compare(value.CompareTo(reference));

    protected abstract bool Compare(int comparison);
}
