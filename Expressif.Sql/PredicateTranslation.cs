using System.Collections.Frozen;
using DubUrl.QueryModel;

namespace Expressif.Sql;

/// <summary>
/// A provider-independent predicate and its named parameter values.
/// </summary>
public sealed class PredicateTranslation
{
    internal PredicateTranslation(Predicate predicate, Parameter parameter, decimal threshold)
    {
        Predicate = predicate;
        Bindings = new Dictionary<string, object?> { [parameter.Name] = threshold }
            .ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the Boolean expression for a projection or filter.
    /// </summary>
    /// <value>The translated QueryModel predicate.</value>
    public Predicate Predicate { get; }

    /// <summary>
    /// Gets the values keyed by their logical names, before a renderer assigns placeholders.
    /// </summary>
    /// <value>The read-only set of parameter bindings for this predicate.</value>
    public IReadOnlyDictionary<string, object?> Bindings { get; }
}
