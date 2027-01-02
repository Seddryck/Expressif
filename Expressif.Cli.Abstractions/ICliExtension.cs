using System.CommandLine;
using System.Data;
using Expressif.Observability;

namespace Expressif.Cli.Abstractions;

/// <summary>Capabilities registered once per host. Keep invocation state in the returned bindings.</summary>
public interface ICliExtension
{
    CliExtensionDescriptor Descriptor { get; }

    IEnumerable<CliSetting> Settings => [];

    IEnumerable<Option> Options(string command) => [];

    /// <summary>Validate parsed options and optionally claim the input. Throw FormatException for invalid combinations.</summary>
    CliSource? Bind(ParseResult result, CliInput input) => null;

    /// <summary>Start one observation per execution, before opening input.</summary>
    IExpressionObservation? Observe(CliExecution execution) => null;
}

/// <summary>Id is the stable, case-insensitive CLI and configuration identifier, independent of assembly names.</summary>
public sealed record CliExtensionDescriptor(string Id, string Description, bool EnabledByDefault);

public sealed record CliSetting(
    string Key, string DefaultValue, Func<string, string> Validate,
    string? EnvironmentVariable = null, bool Boolean = false, bool Sensitive = false);

public sealed record CliInput(
    string? Path, string? Format, IReadOnlyList<string> Options,
    bool HasInput, bool HasBatch, bool Collect, bool Scalar, CancellationToken CancellationToken = default);

/// <summary>Open a reader on a borrowed stream. The host disposes the reader before closing the stream.</summary>
public sealed record CliSource(string Name, Func<Stream, IDataReader> Open);

public sealed record CliExecution(
    string Command, string Expression, Func<string, string> GetSetting,
    string? SourcePath = null, string? Format = null, string? Reader = null,
    ParseResult? Arguments = null);
