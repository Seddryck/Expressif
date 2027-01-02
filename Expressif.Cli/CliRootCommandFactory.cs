using System.CommandLine;
using Expressif.Cli.Configuration;
using Expressif.Cli.Commands;
using Expressif.Cli.Application;

namespace Expressif.Cli;

internal static class CliRootCommandFactory
{
    public static RootCommand Create(CliComposition? composition = null, CliConfiguration? configuration = null)
    {
        configuration ??= composition?.Configuration ?? CliConfiguration.CreateDefault();
        composition ??= CliComposition.CreateDefault(configuration);

        // Keep configuration management available to repair a malformed activation value.
        ActiveExtensions active;
        string? configurationError = null;
        try
        {
            active = configuration.Activate();
        }
        catch (Exception exception) when (exception is FormatException or IOException or UnauthorizedAccessException)
        {
            active = new ActiveExtensions([]);
            configurationError = $"Configuration error: {exception.Message}";
        }

        var rootCommand = new RootCommand("Parse, bind, evaluate, run and validate Expressif expressions.");

        rootCommand.Subcommands.Add(ParseCommand.Create(composition.Parse));
        rootCommand.Subcommands.Add(BindCommand.Create(composition.Bind));
        rootCommand.Subcommands.Add(PlanCommand.Create(composition.Plan, composition.TextFiles));
        rootCommand.Subcommands.Add(EvaluateCommand.Create(composition.Evaluate, composition.TextFiles, configuration, active));
        rootCommand.Subcommands.Add(RunCommand.Create(composition.Run, configuration, active));
        rootCommand.Subcommands.Add(ValidateCommand.Create(composition.Validate, composition.TextFiles));
        rootCommand.Subcommands.Add(HelpCommand.Create(composition.Help));
        rootCommand.Subcommands.Add(ReplCommand.Create(composition.Repl, configuration));
        rootCommand.Subcommands.Add(VersionCommand.Create());
        rootCommand.Subcommands.Add(ConfigCommand.Create(configuration));
        rootCommand.Subcommands.Add(ExtensionCommand.Create(configuration));
        foreach (var command in rootCommand.Subcommands.Where(command => command.Name is "evaluate" or "run" or "repl"))
        {
            if (configurationError is not null)
                command.Validators.Add(result => result.AddError(configurationError));
            else if (command.Name != "repl")
                active.Configure(command);
        }

        return rootCommand;
    }
}
