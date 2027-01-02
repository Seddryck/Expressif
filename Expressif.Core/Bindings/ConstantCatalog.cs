using System.Collections.Frozen;

namespace Expressif.Bindings;

internal sealed class ConstantCatalog
{
    internal static ConstantCatalog Default { get; } = new(new Dictionary<string, object>
    {
        ["pi"] = 3.1415926535897932384626433833m,
        ["e"] = 2.7182818284590452353602874714m,
    });

    private readonly FrozenDictionary<string, object> values;

    internal ConstantCatalog(IDictionary<string, object> values)
        => this.values = values.ToFrozenDictionary(StringComparer.Ordinal);

    internal object? Resolve(string name)
        => values.GetValueOrDefault(name);
}
