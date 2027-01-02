using System.CommandLine;
using Expressif.Cli.Configuration;

namespace Expressif.Cli.Commands;

internal static class ExtensionCommand
{
    public static Command Create(CliConfiguration configuration)
    {
        var command = new Command("extension", "Manage registered CLI extensions.");
        var list = new Command("list", "List registered extensions and their effective state.");
        list.SetAction(_ => ConfigCommand.Execute(() =>
        {
            Console.WriteLine("Identifier\tStatus\tVersion\tAssembly");
            foreach (var extension in configuration.Extensions.Registered)
            {
                var id = extension.Descriptor.Id;
                var assembly = extension.GetType().Assembly;
                Console.WriteLine($"{id}\t{Status(id)}\t{VersionFormatter.GetVersion(assembly)}\t{assembly.GetName().Name}");
            }
        }));
        command.Subcommands.Add(list);

        foreach (var operation in new[] { "show", "enable", "disable" })
        {
            var action = new Command(operation, operation switch
            {
                "show" => "Show extension identity and activation details.",
                "enable" => "Enable an extension for subsequent invocations.",
                _ => "Disable an extension for subsequent invocations.",
            });
            var identifier = new Argument<string>("id") { Description = "Stable extension identifier." };
            action.Arguments.Add(identifier);
            action.SetAction(result => ConfigCommand.Execute(() =>
            {
                var extension = configuration.Extensions.Resolve(result.GetValue(identifier)!);
                var descriptor = extension.Descriptor;
                var key = $"extensions.{descriptor.Id}.enabled";
                if (operation != "show")
                {
                    configuration.Set(key, operation == "enable" ? "true" : "false");
                    Console.WriteLine($"{descriptor.Id} {Status(descriptor.Id)}");
                    return;
                }

                var type = extension.GetType();
                Console.WriteLine($"Identifier: {descriptor.Id}");
                Console.WriteLine($"Description: {descriptor.Description}");
                Console.WriteLine($"Status: {Status(descriptor.Id)}");
                Console.WriteLine($"Source: {configuration.GetSource(key)}");
                Console.WriteLine($"Default: {(descriptor.EnabledByDefault ? "enabled" : "disabled")}");
                Console.WriteLine($"Assembly: {type.Assembly.GetName().Name}");
                Console.WriteLine($"Type: {type.FullName}");
                Console.WriteLine($"Version: {VersionFormatter.GetVersion(type.Assembly)}");
            }));
            command.Subcommands.Add(action);
        }
        return command;

        string Status(string id) => configuration.Get($"extensions.{id}.enabled") == "true" ? "enabled" : "disabled";
    }
}
