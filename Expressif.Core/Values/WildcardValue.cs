namespace Expressif.Values;

/// <summary>Marks a tuple position with no common value.</summary>
public sealed class WildcardValue
{
    private WildcardValue() { }

    public static WildcardValue Instance { get; } = new();

    public override string ToString() => "*";
}
