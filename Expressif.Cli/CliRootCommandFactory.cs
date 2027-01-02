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
        var rootCommand = new RootCommand("Parse, bind, evaluate, run and validate Expressif expressions.");

        rootCommand.Subcommands.Add(ParseCommand.Create(composition.Parse));
        rootCommand.Subcommands.Add(BindCommand.Create(composition.Bind));
        rootCommand.Subcommands.Add(PlanCommand.Create(composition.Plan, composition.TextFiles));
        rootCommand.Subcommands.Add(EvaluateCommand.Create(composition.Evaluate, composition.TextFiles, configuration));
        rootCommand.Subcommands.Add(RunCommand.Create(composition.Run, configuration));
        rootCommand.Subcommands.Add(ValidateCommand.Create(composition.Validate, composition.TextFiles));
        rootCommand.Subcommands.Add(HelpCommand.Create(composition.Help));
        rootCommand.Subcommands.Add(ReplCommand.Create(composition.Repl, configuration));
        rootCommand.Subcommands.Add(VersionCommand.Create());
        rootCommand.Subcommands.Add(ConfigCommand.Create(configuration));

        foreach (var command in rootCommand.Subcommands.Where(command => command.Name is "evaluate" or "run"))
            configuration.Extensions.Configure(command);

        return rootCommand;
    }
}
