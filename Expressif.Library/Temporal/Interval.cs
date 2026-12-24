using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Expressif.Library.Numeric;
using Expressif.Values;

namespace Expressif.Library.Temporal;

/// <summary>
/// Returns true if the temporal value passed as argument is between the lower bound and the upper bound defined in the interval. Returns `false` otherwise.
/// </summary>
public class ContainedIn : BaseDateTimePredicate
{
    public Func<IInterval> Interval { get; }

    /// <param name="interval">A temporal interval to compare to the argument.</param>
    public ContainedIn(Func<IInterval> interval)
        => Interval = interval;

    protected override bool EvaluateDateTime(DateTime dt)
        => Interval.Invoke() is Interval<DateTime> interval && interval.Contains(dt);

    protected override bool EvaluateDateTimeOffset(DateTimeOffset value)
        => Interval.Invoke() is Interval<DateTimeOffset> interval && interval.Contains(value);
}
