using System.Data;

namespace Expressif.Readers;

/// <summary>Opens named tabular readers over caller-owned streams.</summary>
public sealed class ReaderRegistry
{
    private readonly Dictionary<string, Func<IReadOnlyList<string>, Func<Stream, IDataReader>>> readers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pocket-csv"] = options => CsvReaderFactory.Bind(options),
    };

    public void Register(string name, Func<Stream, IReadOnlyList<string>, IDataReader> open)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(open);
        if (!readers.TryAdd(name, options => stream => open(stream, options)))
            throw new ArgumentException($"Reader '{name}' is already registered.", nameof(name));
    }

    public Func<Stream, IDataReader> Resolve(string name, IReadOnlyList<string>? options = null)
        => readers.TryGetValue(name, out var bind) ? bind(options ?? [])
            : throw new FormatException($"Unknown reader '{name}'. Available readers: {string.Join(", ", readers.Keys)}.");
}
