using System.Collections.Generic;
using Expressif.Functions;
using Expressif.Values.Casters;

namespace Expressif.Library.Array.Aggregation;

/// <summary>
/// Returns the arithmetic mean of the accumulated numeric values.
/// </summary>
[Function(prefix: "", Name = "average")]
public class AverageAccumulator : BaseArrayAggregation
{
    public override IAggregationSession CreateSession() => new Session();

    private sealed class Session : IAggregationSession
    {
        private readonly NumericCaster caster = new();
        private decimal sum;
        private long count;

        public void Add(object? item)
        {
            if (item is null)
                return;

            var nextCount = checked(count + 1);
            sum += caster.Cast(item);
            count = nextCount;
        }

        public object? Snapshot() => count == 0 ? null : sum / count;
    }
}

/// <summary>
/// Returns the exact median of the accumulated numeric values.
/// </summary>
[Function(prefix: "", Name = "median")]
public class MedianAccumulator : BaseArrayAggregation
{
    public override IAggregationSession CreateSession() => new Session();

    private sealed class Session : IAggregationSession
    {
        private readonly NumericCaster caster = new();
        private readonly PriorityQueue<decimal, decimal> lower = new(Comparer<decimal>.Create((x, y) => y.CompareTo(x)));
        private readonly PriorityQueue<decimal, decimal> upper = new();

        public void Add(object? item)
        {
            if (item is null)
                return;

            // Transfer the boundary value so the lower half holds the extra item for odd counts.
            var value = caster.Cast(item);
            var (source, target) = lower.Count == upper.Count ? (upper, lower) : (lower, upper);
            var boundary = source.EnqueueDequeue(value, value);
            target.Enqueue(boundary, boundary);
        }

        public object? Snapshot()
        {
            if (lower.Count == 0)
                return null;

            var left = lower.Peek();
            if (lower.Count != upper.Count)
                return left;

            var right = upper.Peek();
            // Add before dividing to round tiny midpoints only once. Use the difference near the limits.
            return (left > 0 && right > decimal.MaxValue / 2) || (right < 0 && left < decimal.MinValue / 2)
                ? left + ((right - left) / 2)
                : (left + right) / 2;
        }
    }
}
