using Expressif.Cli.Expressions;
using Expressif.Cli.Configuration;
using Expressif.Cli.Infrastructure;
using Expressif.Cli.Inputs;
using Expressif.Library.Catalog;
using Expressif.OpenLineage.Cli;
using Expressif.Readers.Cli;

namespace Expressif.Cli.Application;

internal sealed record CliComposition(
    ParseHandler Parse,
    BindHandler Bind,
    PlanHandler Plan,
    EvaluateHandler Evaluate,
    RunHandler Run,
    ValidateHandler Validate,
    HelpHandler Help,
    Func<ReplHost> Repl,
    IStrictUtf8TextReader TextFiles,
    CliConfiguration? Configuration = null)
{
    internal static CliExtensions StandardExtensions() => new(new ReadersExtension(), new OpenLineageExtension());

    public static CliComposition CreateDefault(CliConfiguration? configuration = null, Func<Stream>? standardInput = null)
    {
        configuration ??= CliConfiguration.CreateDefault();
        var expressions = new ExpressionService();
        var syntax = new SyntaxService();
        var values = new CliInputValueParser();
        var textFiles = new StrictUtf8TextReader();
        var sourceInfrastructure = new SourceInfrastructure(expressions, textFiles);
        IFileSourceProvider[] providers =
        [
            new JsonFileSourceProvider(sourceInfrastructure),
            new ExpressionFileSourceProvider(sourceInfrastructure),
        ];
        var sources = new SourcePipeline(providers, sourceInfrastructure, standardInput);

        return new CliComposition(
            new ParseHandler(syntax),
            new BindHandler(syntax),
            new PlanHandler(syntax),
            new EvaluateHandler(expressions, values, sources),
            new RunHandler(expressions, values, textFiles, sources),
            new ValidateHandler(expressions),
            new HelpHandler(new FunctionCatalogService(FunctionCatalog.Default)),
            () => new ReplHost(new ReplSession(expressions, configuration), new ConsoleReplTerminal()),
            textFiles, configuration);
    }
}
