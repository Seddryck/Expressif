namespace Expressif.Library.Text.Character;

/// <summary>
/// Removes the final character, treating CRLF as one line ending.
/// </summary>
[Function(prefix: "", aliases: ["chop"])]
[Scope("text/character")]
public sealed class RemoveLastChar : Function<string?, string?>
{
    public override string? Evaluate(string? value)
    {
        value = TextInput.Normalize(value);
        if (string.IsNullOrEmpty(value))
            return value;

        var pair = value.EndsWith("\r\n", StringComparison.Ordinal)
            || (value.Length >= 2 && char.IsSurrogatePair(value, value.Length - 2));
        return pair ? value[..^2] : value[..^1];
    }
}

/// <summary>
/// Removes one trailing CR, LF or CRLF sequence.
/// </summary>
[Function(prefix: "", aliases: ["chomp"])]
[Scope("text/character")]
public sealed class RemoveLineEnd : Function<string?, string?>
{
    public override string? Evaluate(string? value)
    {
        value = TextInput.Normalize(value);
        if (string.IsNullOrEmpty(value))
            return value;

        if (value.EndsWith("\r\n", StringComparison.Ordinal))
            return value[..^2];

        return value[^1] is '\r' or '\n' ? value[..^1] : value;
    }
}
