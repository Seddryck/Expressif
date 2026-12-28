namespace Expressif.Library.Text;

internal static class TextInput
{
    internal static string? Normalize(string? value)
        => value switch
        {
            "(null)" => null,
            "(empty)" => string.Empty,
            "(blank)" => " ",
            _ => value,
        };
}
