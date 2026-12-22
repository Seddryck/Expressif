using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Expressif.Library.Special;
using Expressif.Values;
using Expressif.Values.Casters;
using Expressif.Values.Special;

namespace Expressif.Library.Temporal;

public abstract class BaseTimePartChangeFunction : BaseTemporalFunction
{ }

/// <summary>
/// returns a temporal value corresponding to the same instant of the argument value but with a new value for the second part.
/// </summary>
public class ChangeOfHour : BaseTimePartChangeFunction
{
    public Func<int> Hour { get; }
    /// <param name="hour">The hour to set.</param>
    public ChangeOfHour(Func<int> hour)
        => Hour = hour;

    protected override object EvaluateDateTime(DateTime value)
    {
        var newHour = Hour.Invoke();
        if (newHour < 0 || newHour > 23)
            return Expressif.Values.Special.Null.Instance;
        return new DateTime(value.Year, value.Month, value.Day, newHour, value.Minute, value.Second, value.Millisecond).AddTicks(value.Ticks % TimeSpan.TicksPerMillisecond);
    }
}

/// <summary>
/// returns a temporal value corresponding to the same instant of the argument value but with a new value for the second part.
/// </summary>
public class ChangeOfMinute : BaseTimePartChangeFunction
{
    public Func<int> Minute { get; }
    /// <param name="minute">The minute to set.</param>
    public ChangeOfMinute(Func<int> minute)
        => Minute = minute;

    protected override object EvaluateDateTime(DateTime value)
    {
        var newMinute = Minute.Invoke();
        if (newMinute < 0 || newMinute > 59)
            return Expressif.Values.Special.Null.Instance;
        return new DateTime(value.Year, value.Month, value.Day, value.Hour, newMinute, value.Second, value.Millisecond).AddTicks(value.Ticks % TimeSpan.TicksPerMillisecond);
    }
}

/// <summary>
/// returns a temporal value corresponding to the same instant of the argument value but with a new value for the second part.
/// </summary>
public class ChangeOfSecond : BaseTimePartChangeFunction
{
    public Func<int> Second { get; }
    /// <param name="second">The second to set.</param>
    public ChangeOfSecond(Func<int> second)
        => Second = second;

    protected override object EvaluateDateTime(DateTime value)
    {
        var newSecond = Second.Invoke();
        if (newSecond < 0 || newSecond > 59)
            return Expressif.Values.Special.Null.Instance;
        return new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, newSecond, value.Millisecond).AddTicks(value.Ticks % TimeSpan.TicksPerMillisecond);
    }
}
