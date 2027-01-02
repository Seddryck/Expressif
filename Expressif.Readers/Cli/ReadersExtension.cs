using System.CommandLine;
using Expressif.Cli.Abstractions;

namespace Expressif.Readers.Cli;

/// <summary>Provides CSV by default and lets callers select a registered reader for files or stdin.</summary>
public sealed class ReadersExtension : ICliExtension
{
    public CliExtensionDescriptor Descriptor { get; } = new("readers", "Read tabular data from files and standard input.", EnabledByDefault: true);

    private readonly ReaderRegistry readers;

    public ReadersExtension(ReaderRegistry? readers = null)
        => this.readers = readers ?? new ReaderRegistry();

    public IEnumerable<Option> Options(string command)
    {
        if (command is "run" or "evaluate")
            yield return new Option<string>("--reader") { Description = "Read a file or stdin with a named reader (e.g. pocket-csv)." };
    }

    public CliSource? Bind(ParseResult result, CliInput input)
    {
        var name = result.GetValue<string?>("--reader");
        if (name is null)
        {
            if (input.Collect || input.Path is null || !string.Equals(
                input.Format ?? Path.GetExtension(input.Path).TrimStart('.'), "csv", StringComparison.OrdinalIgnoreCase))
                return null;
            return new CliSource("pocket-csv", CsvReaderFactory.Bind(input.Options, detect: false));
        }
        if (input.HasInput || input.HasBatch || input.Collect || input.Format is not null)
        {
            throw new FormatException("The --reader option cannot be combined with --input, --batch, --collect or --format.");
        }

        return new CliSource(name, readers.Resolve(name, input.Options));
    }
}
