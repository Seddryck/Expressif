using System.Text.RegularExpressions;

namespace Expressif.Library.Text.Concatenation;

/// <summary>
/// Replaces every non-overlapping regular expression match in source order.
/// </summary>
[Function(prefix: "")]
[Scope("text/concatenation")]
public sealed class ReplaceRegex : Function<string?, string?>
{
    public Func<string> Pattern { get; }
    public Func<string> Replacement { get; }

    /// <param name="pattern">The .NET regular expression to match.</param>
    /// <param name="replacement">The replacement template for each match.</param>
    public ReplaceRegex(Func<string> pattern, Func<string> replacement)
        => (Pattern, Replacement) = (pattern, replacement);

    public override string? Evaluate(string? value)
    {
        value = TextInput.Normalize(value);
        var pattern = Pattern();
        var replacement = Replacement();
        return value is null ? null : Regex.Replace(value, pattern, replacement, RegexOptions.None, TimeSpan.FromSeconds(1));
    }
}

/// <summary>
/// Replaces every non-overlapping occurrence of a literal substring in source order.
/// </summary>
[Function(prefix: "")]
[Scope("text/concatenation")]
public sealed class ReplaceSubstring : Function<string?, string?>
{
    public Func<string> Pattern { get; }
    public Func<string> Replacement { get; }

    /// <param name="pattern">The literal substring to find.</param>
    /// <param name="replacement">The text to insert for each occurrence.</param>
    public ReplaceSubstring(Func<string> pattern, Func<string> replacement)
        => (Pattern, Replacement) = (pattern, replacement);

    public override string? Evaluate(string? value)
    {
        value = TextInput.Normalize(value);
        var pattern = Pattern();
        var replacement = Replacement();
        return pattern.Length == 0 ? value : value?.Replace(pattern, replacement, StringComparison.Ordinal);
    }
}
