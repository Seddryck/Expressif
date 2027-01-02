using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

/// <summary>Reusable binding. Native expressions and lazy frames returned by its methods belong to the caller.</summary>
public sealed class PolarsTranslation
{
    private readonly string column;
    private readonly IReadOnlyList<Func<Expr, Expr>> steps;

    internal PolarsTranslation(string column, IReadOnlyList<Func<Expr, Expr>> steps, ScalarLogicalSchema output, bool approximate)
        => (this.column, this.steps, Output, UsesApproximateArithmetic) = (column, steps, output, approximate);

    public ScalarLogicalSchema Output { get; }

    /// <summary>Gets a value indicating whether any step uses Float64, including before a predicate.</summary>
    /// <value>True when the bound pipeline includes approximate arithmetic.</value>
    public bool UsesApproximateArithmetic { get; }

    public Expr CreateExpression()
    {
        var current = Col(column);
        foreach (var step in steps)
        {
            using var previous = current;
            current = step(previous);
        }
        return current;
    }

    public LazyFrame Select(LazyFrame source, string alias)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        using var expression = CreateExpression();
        using var projection = expression.Alias(alias);
        return source.Select(projection);
    }

    public LazyFrame Filter(LazyFrame source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (Output.Type != "boolean")
            throw new NotSupportedException("A Polars filter requires a Boolean result.");
        using var predicate = CreateExpression();
        return source.Filter(predicate);
    }
}
