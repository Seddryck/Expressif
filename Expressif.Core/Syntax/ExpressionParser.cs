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
        catch (ExpressifSyntaxException exception) when (exception.Errors.Any(IsAtan2))
        {
            // Expressif.Syntax 1.0 accepts only letters in callable names. Substitute
            // the equal-length alias only at reported errors to preserve source offsets.
            var source = text.ToCharArray();
            foreach (var error in exception.Errors.Where(IsAtan2))
                "angle".CopyTo(0, source, error.Span.Start, error.Span.Length);

            return ExpressifSyntax.Parse(new string(source));
        }

        static bool IsAtan2(SyntaxError error)
            => error.Text.Equals("atan2", StringComparison.OrdinalIgnoreCase);
    }

    RootExpressionSyntax IExpressionParser.Parse(string text)
        => Parse(text);
}
