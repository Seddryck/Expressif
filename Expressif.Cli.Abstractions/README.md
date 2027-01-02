# Expressif.Cli.Abstractions

Implement `ICliExtension` in a library that references this package. The library can contribute any combination of options, settings, input providers and observers. It has no dependency on the CLI executable.

## Register an extension

The CLI host registers instances in `CliComposition.StandardExtensions()`. The shipped composition uses the following expression.

```csharp
new CliExtensions(new ReadersExtension(), new OpenLineageExtension())
```

Register a new instance here when building a custom distribution. An empty `new CliExtensions()` disables all contributions. The host uses explicit registration and does not scan for assemblies.

Each extension declares a stable identifier in its `Descriptor`. The ID must
start with an ASCII letter or digit and may also contain hyphens and underscores.
Registration rejects duplicate IDs regardless of case. Keep the ID stable across
package and type renames because the CLI stores it in `extensions.<id>.enabled`.

Use `expressif extension show table` to inspect the example extension after
registering it. Run `expressif extension enable table` to override its opt-in
default, or `expressif config unset extensions.table.enabled` to restore it.
Disabled extensions keep their settings and contribute no options, bindings
or observations.

## Contribute a reader

This example adds an option to one command. The reader factory takes a borrowed stream and returns an open data reader.

```csharp
using System.CommandLine;
using System.Data;
using Expressif.Cli.Abstractions;

public sealed class TableExtension(Func<Stream, IDataReader> open) : ICliExtension
{
    public CliExtensionDescriptor Descriptor { get; } =
        new("table", "Read table rows.", EnabledByDefault: false);

    public IEnumerable<Option> Options(string command)
    {
        if (command == "run")
            yield return new Option<bool>("--table") { Description = "Read table rows." };
    }

    public CliSource? Bind(ParseResult result, CliInput input)
    {
        if (result.CommandResult.Command.Name != "run" || !result.GetValue<bool>("--table"))
            return null;
        if (input.HasInput || input.HasBatch || input.Format is not null)
            throw new FormatException("Choose a single input mode.");
        return new CliSource("table", open);
    }
}
```

The host asks extensions for fresh options when building `run` and `evaluate`. It checks aliases and names for conflicts. Each invocation binds its own parsed values before opening a file or stdin. Return null to leave input selection to other providers. Two providers claiming one invocation cause an input error.

The host opens the stream during enumeration. It disposes the reader and then the stream on completion, failure, cancellation between rows or early stop. Consume the supplied cancellation token in any additional long-running work.

## Settings and observers

Expose `CliSetting` records with unique `section.key` names. Supply a default and a validator that returns normalized text or throws `FormatException`. Boolean settings persist as JSON booleans. A nonblank environment override takes precedence over JSON, then the default applies. Sensitive settings are masked in `config list`.

Implement `Observe(CliExecution)` to return a fresh `IExpressionObservation` for each invocation or REPL evaluation. Return null to opt out. Use `GetSetting` for effective configuration and `Arguments` for parsed command options. REPL evaluations have no parse result. The context includes expression text and available source, reader and format metadata.

Observation starts before opening the input. All rows of a run share one lifecycle. The host calls `Complete` or `Fail`, then disposes observations in reverse registration order. Observer failures go to stderr without changing the execution outcome. The OpenLineage extension demonstrates optional function and flow observation.
