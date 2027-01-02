using System.CommandLine;
using Expressif.Cli.Application;
using Expressif.Cli.Inputs;
using Expressif.Serialization;
using Expressif.Values;

namespace Expressif.Cli.Commands;

internal static class RunCommand
{
    public static Command Create(RunHandler handler, Configuration.CliConfiguration configuration, ActiveExtensions active)
    {
        var expression = new Argument<string?>("expression") { Arity = ArgumentArity.ZeroOrOne, Description = "Expression to evaluate." };
        var input = new Option<string[]>("--input") { Description = "Input row passed to the expression. Repeat --input to add rows." };
        input.Aliases.Add("-i");
        var batch = new Option<string[]>("--batch") { Description = "Enumerable batch input. Each direct element is evaluated as one row." };
        var file = new Option<string?>("--file") { Description = "Path to a UTF-8 file containing the expression to evaluate." };
        file.Aliases.Add("-f");
        var plan = new Option<string?>("--plan") { Description = "Path to a versioned logical-plan JSON file to evaluate." };
        var source = new Option<string?>("--source") { Description = "Path to a source file returning rows as IEnumerable or IDataReader." };
        source.Aliases.Add("-s");
        var format = new Option<SourceFormat?>("--format") { Description = "Input format override: csv or json." };
        var sourceOptions = new Option<string[]>("--source-option") { Description = "Source-specific setting in <name>=<value> form. Repeat to add settings." };
        var scalar = new Option<bool>("--scalar") { Description = "Treat each source row as a single value. The source must contain exactly one column." };
        var output = new Option<ValueSerializationFormat?>("--output") { Description = "Output format: raw or json." };
        var raw = new Option<bool>("--raw") { Description = "Shortcut for --output raw." };
        var outputStyle = new Option<ValueFormat?>("--output-style") { Description = "Output style: compact or pretty." };
        var pretty = new Option<bool>("--pretty") { Description = "Shortcut for --output-style pretty." };
        var compact = new Option<bool>("--compact") { Description = "Shortcut for --output-style compact." };
        var indent = new Option<string?>("--indent") { Description = "Pretty-output indentation: a space count from 0 to 8, or tab." };
        var command = new Command("run", "Evaluate an Expressif expression for each element of an input sequence.");
        command.Arguments.Add(expression);
        command.Options.Add(input);
        command.Options.Add(batch);
        command.Options.Add(source);
        command.Options.Add(format);
        command.Options.Add(scalar);
        command.Options.Add(sourceOptions);
        command.Options.Add(file);
        command.Options.Add(plan);
        command.Options.Add(output);
        command.Options.Add(raw);
        command.Options.Add(outputStyle);
        command.Options.Add(pretty);
        command.Options.Add(compact);
        command.Options.Add(indent);
        command.SetAction((result, token) => Task.FromResult(Execute(result, token)));
        return command;

        int Execute(ParseResult result, CancellationToken cancellationToken)
        {
            Abstractions.CliSource? provider;
            try
            {
                provider = active.Bind(result, new(result.GetValue(source), result.GetValue(format)?.ToString(),
                    result.GetValue(sourceOptions) ?? [], result.GetResult(input) is not null, result.GetResult(batch) is not null,
                    false, result.GetValue(scalar), cancellationToken));
            }
            catch (FormatException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return ExitCodes.InvalidExpressionOrInput;
            }
            return handler.Execute(new RunRequest(
                result.GetValue(expression), result.GetValue(file), result.GetValue(plan), result.GetValue(input) ?? [], result.GetValue(batch)?.FirstOrDefault(),
                result.GetValue(source), result.GetValue(format), result.GetValue(sourceOptions) ?? [], result.GetValue(scalar),
                result.GetResult(input) is not null, result.GetResult(batch) is not null, result.GetResult(source) is not null || provider is not null,
                result.GetResult(sourceOptions) is not null, result.GetResult(batch)?.IdentifierTokenCount ?? 0,
                result.GetValue(output), result.GetValue(raw),
                result.GetValue(outputStyle), result.GetValue(pretty), result.GetValue(compact), result.GetValue(indent), provider, result, cancellationToken), configuration, active);
        }
    }
}
