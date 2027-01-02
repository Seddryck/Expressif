using Expressif.Bindings;
using Expressif.Cli.Configuration;
using Expressif.Cli.Commands;
using Expressif.Cli.Expressions;
using Expressif.Cli.Inputs;
using Expressif.Cli.Infrastructure;
using Expressif.Serialization;
using Expressif.Syntax;
using Expressif.Values;

namespace Expressif.Cli.Application;

internal sealed record RunRequest(
    string? InlineExpression,
    string? ExpressionFilePath,
    string? PlanFilePath,
    string[] InputRows,
    string? BatchInput,
    string? SourcePath,
    SourceFormat? SourceFormat,
    string[] SourceOptions,
    bool Scalar,
    bool HasInput,
    bool HasBatch,
    bool HasSource,
    bool HasSourceOptions,
    int BatchOccurrences,
    ValueSerializationFormat? Output = null,
    bool Raw = false,
    ValueFormat? OutputStyle = null,
    bool Pretty = false,
    bool Compact = false,
    string? Indent = null,
    Abstractions.CliSource? Provider = null,
    System.CommandLine.ParseResult? Arguments = null,
    CancellationToken CancellationToken = default);

internal sealed class RunHandler(
    IExpressionService expressions,
    IInputValueParser values,
    IStrictUtf8TextReader textFiles,
    SourcePipeline sources)
{
    public int Execute(RunRequest request, CliConfiguration settings, ActiveExtensions active)
    {
        var requestError = RunRequestValidator.Validate(request);
        if (requestError is not null)
        {
            Console.Error.WriteLine(requestError);
            return ExitCodes.InvalidExpressionOrInput;
        }

        if (!ConfiguredOutput.TryResolve(settings, "run",
                request.Output, request.Raw, request.OutputStyle, request.Pretty, request.Compact, request.Indent,
                out var serializer, out var formatting, out var outputError))
        {
            Console.Error.WriteLine(outputError);
            return ExitCodes.InvalidExpressionOrInput;
        }

        if (!ExpressionCommandSourceResolver.TryResolve(
                request.InlineExpression,
                request.ExpressionFilePath,
                request.PlanFilePath,
                textFiles,
                out var source))
        {
            return ExitCodes.InvalidExpressionOrInput;
        }

        using var observation = active.Observe(new("run", source.Text, settings.Get,
            request.SourcePath, request.SourceFormat?.ToString(), request.Provider?.Name, request.Arguments));
        var inputs = request.HasSource
            ? sources.Read(request.SourcePath, request.SourceOptions, request.Scalar, request.SourceFormat, request.Provider, request.CancellationToken)
            : BuildInputSource(request).Read();
        var context = new Context();
        IExpression expression;
        try
        {
            expression = source.Plan is not null
                ? expressions.CompileOpen(source.Plan, context)
                : expressions.CompileOpen(source.Code!, context);
        }
        catch (Exception exception) when (exception is ExpressifSyntaxException
                                          or BindingException
                                          or LogicalPlanBindingException
                                          or NotImplementedFunctionException
                                          or MissingOrUnexpectedParametersFunctionException)
        {
            observation?.Fail(exception);
            return ExpressionCommandSourceResolver.WriteValidationError(exception, source);
        }
        catch (Exception exception)
        {
            observation?.Fail(exception);
            Console.Error.WriteLine($"Unexpected error: {exception.Message}");
            return ExitCodes.UnexpectedInternalError;
        }

        try
        {
            foreach (var result in RunEvaluator.Evaluate(expression, inputs))
                Console.Out.WriteLine(serializer.Serialize(result, formatting));
            observation?.Complete();
            return ExitCodes.Success;
        }
        catch (FormatException exception)
        {
            observation?.Fail(exception);
            Console.Error.WriteLine(exception.Message);
            return ExitCodes.InvalidExpressionOrInput;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            observation?.Fail(exception);
            CommandDiagnosticWriter.WriteLine(exception.Message);
            return ExitCodes.EvaluationFailed;
        }
    }

    internal IEnumerable<object?> BuildSourceRows(
        string? sourcePath,
        IReadOnlyList<string> sourceOptions,
        bool scalar = false,
        SourceFormat? format = null)
        => sources.Read(sourcePath, sourceOptions, scalar, format);

    private IRunInputSource BuildInputSource(RunRequest request)
    {
        var repeated = new RepeatedInputSource(request.InputRows, values);
        return request.HasBatch
            ? new CompositeInputSource(repeated, new BatchInputSource(request.BatchInput, values))
            : repeated;
    }
}
