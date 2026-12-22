using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Expressif.Values;

namespace Expressif.Library.Temporal;

/// <summary>
/// Returns true if the temporal value passed as argument is equal to the temporal value passed as parameter.
/// </summary>
public class SameInstant : BaseDateTimePredicateReference
{
    /// <param name="reference">A temporal value to compare to the argument.</param>
    public SameInstant(Func<object?> reference)
        : base(reference) { }

    protected override bool Compare(int comparison) => comparison == 0;
}

/// <summary>
/// Returns true if the temporal value passed as argument is chronologically after the temporal value passed as parameter. Returns `false` otherwise.
/// </summary>
public class After : BaseDateTimePredicateReference
{
    /// <param name="reference">A temporal value to compare to the argument.</param>
    public After(Func<object?> reference)
        : base(reference) { }

    protected override bool Compare(int comparison) => comparison > 0;
}

/// <summary>
/// Returns true if the temporal value passed as argument is chronologically after the temporal value passed as parameter or if the two values represent the same instant . Returns `false` otherwise.
/// </summary>
public class AfterOrSameInstant : BaseDateTimePredicateReference
{
    /// <param name="reference">A temporal value to compare to the argument.</param>
    public AfterOrSameInstant(Func<object?> reference)
        : base(reference) { }

    protected override bool Compare(int comparison) => comparison >= 0;
}

/// <summary>
/// Returns true if the temporal value passed as argument is chronologically before the temporal value passed as parameter. Returns `false` otherwise.
/// </summary>
public class Before : BaseDateTimePredicateReference
{
    /// <param name="reference">A temporal value to compare to the argument</param>
    public Before(Func<object?> reference)
        : base(reference) { }

    protected override bool Compare(int comparison) => comparison < 0;
}

/// <summary>
/// Returns true if the temporal value passed as argument is chronologically before the temporal value passed as parameter or if the two values represent the same instant . Returns `false` otherwise.
/// </summary>
public class BeforeOrSameInstant : BaseDateTimePredicateReference
{
    /// <param name="reference">A temporal value to compare to the argument.</param>
    public BeforeOrSameInstant(Func<object?> reference)
        : base(reference) { }

    protected override bool Compare(int comparison) => comparison <= 0;
}
