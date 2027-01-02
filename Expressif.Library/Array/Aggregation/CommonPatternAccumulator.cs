using System;
using System.Linq;
using Expressif.Functions;
using Expressif.Values;

namespace Expressif.Library.Array.Aggregation;

/// <summary>
/// Returns a tuple that preserves positions equal across all input tuples and marks varying or missing positions with a wildcard.
/// </summary>
[Function(prefix: "", Name = "common-pattern")]
public sealed class CommonPatternAccumulator : BaseArrayAggregation
{
    public override IAggregationSession CreateSession() => new Session();

    private sealed class Session : IAggregationSession
    {
        private IPositionalValue? first;
        private object?[]? pattern;
        private int maxArity;

        public void Add(object? item)
        {
            if (item is not IPositionalValue tuple)
                throw new InvalidCastException("Common-pattern aggregation requires tuple values.");

            if (first is null)
            {
                first = tuple;
                maxArity = tuple.Arity;
                return;
            }

            pattern ??= Enumerable.Range(0, first.Arity).Select(first.GetPosition).ToArray();
            maxArity = Math.Max(maxArity, tuple.Arity);
            for (var index = 0; index < pattern.Length; index++)
            {
                if (index >= tuple.Arity || !StructuralValueComparer.Instance.Equals(pattern[index], tuple.GetPosition(index)))
                    pattern[index] = WildcardValue.Instance;
            }
        }

        public object? Snapshot()
        {
            if (pattern is null)
                return first;
            if (maxArity == pattern.Length)
                return new TupleValue(pattern);

            var values = new object?[maxArity];
            pattern.CopyTo(values, 0);
            System.Array.Fill(values, WildcardValue.Instance, pattern.Length, maxArity - pattern.Length);
            return new TupleValue(values);
        }
    }
}
