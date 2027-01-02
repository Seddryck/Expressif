namespace Expressif.Syntax;

/// <summary>
/// Provides the standard Expressif syntax parser.
/// </summary>
public sealed class ExpressionParser : IExpressionParser
{
    /// <summary>
    /// Parses source text into its canonical syntax representation.
    /// </summary>
    /// <param name="text">The Expressif source text to parse.</param>
    /// <returns>The root of the parsed syntax tree.</returns>
    public static RootExpressionSyntax Parse(string text)
    {
        try
        {
            return ExpressifSyntax.Parse(text);
        }
        catch (ExpressifSyntaxException) when (text.Contains("log10", StringComparison.OrdinalIgnoreCase))
        {
            // Expressif.Syntax 1.0 accepts only letters and hyphens in function names.
            // Probe with an equal-width identifier, then change only actual calls in the
            // original source so literals, fields, comments and spans stay intact.
            var probe = ExpressifSyntax.Parse(text.Replace("log10", "logxx", StringComparison.OrdinalIgnoreCase));
            var source = text.ToCharArray();
            ReplaceCalls(probe, source);
            return ExpressifSyntax.Parse(new string(source));
        }
    }

    private static void ReplaceCalls(SyntaxNode node, char[] source)
    {
        if (node is FunctionCallSyntax { Name: "logxx" }
            && MemoryExtensions.Equals(source.AsSpan(node.Span.Start, 5), "log10", StringComparison.OrdinalIgnoreCase))
            "log-x".CopyTo(0, source, node.Span.Start, 5);

        foreach (var child in node.Children)
            ReplaceCalls(child, source);
    }

    RootExpressionSyntax IExpressionParser.Parse(string text)
        => Parse(text);
}
