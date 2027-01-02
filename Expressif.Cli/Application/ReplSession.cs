using Expressif.Cli.Commands;
using Expressif.Cli.Expressions;
using Expressif.Cli.Configuration;

namespace Expressif.Cli.Application;

internal enum ReplErrorKind
{
    Input,
    Validation,
    Evaluation,
    Unexpected,
}

internal abstract record ReplResult;

internal sealed record ReplEvaluationResult(object? Value) : ReplResult;

internal sealed record ReplMessageResult(string Message) : ReplResult;

internal sealed record ReplErrorResult(ReplErrorKind Kind, string Message) : ReplResult;

internal sealed class ReplSession
{
    private readonly IExpressionService expressions;
    private readonly Context bindingContext;
    private readonly EvaluationContext evaluationContext;
    private readonly Stack<(bool HasInput, object? Value)> history = new();
    private readonly CliConfiguration? configuration;
    private ActiveExtensions? active;
    private object? currentInput;

    public ReplSession(IExpressionService expressions, CliConfiguration? configuration = null)
        : this(expressions, new Context(), EvaluationContext.Empty)
        => this.configuration = configuration;

    internal ReplSession(
        IExpressionService expressions,
        Context bindingContext,
        EvaluationContext evaluationContext)
        => (this.expressions, this.bindingContext, this.evaluationContext) =
            (expressions, bindingContext, evaluationContext);

    internal bool HasCurrentInput { get; private set; }

    internal object? CurrentInput => currentInput;

    public ReplResult Execute(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var trimmed = source.TrimStart();
        if (trimmed.TrimEnd() == ":undo")
            return Undo();

        var isOpen = trimmed.StartsWith('|');
        if (isOpen && !HasCurrentInput)
            return new ReplErrorResult(ReplErrorKind.Input, "There is no current input. Evaluate a standalone expression first.");

        var code = isOpen
            ? trimmed.StartsWith("|>", StringComparison.Ordinal)
                ? trimmed
                : trimmed[1..].TrimStart()
            : source;
        var settings = configuration ?? CliConfiguration.CreateDefault();
        active ??= settings.Activate();
        using var observation = active.Observe(new("repl", code, settings.Get));
        IExpression expression;
        try
        {
            expression = (isOpen
                    ? expressions.CompileOpen(code, bindingContext)
                    : expressions.CompileClosed(code, bindingContext))
                .WithContext(evaluationContext);
        }
        catch (Exception exception) when (ExpressionFailureClassifier.IsValidation(exception))
        {
            observation?.Fail(exception);
            return new ReplErrorResult(
                ReplErrorKind.Validation,
                CommandErrorFormatter.FormatValidationError(exception, code));
        }
        catch (ExpressionRequiresInputException exception)
        {
            observation?.Fail(exception);
            return new ReplErrorResult(ReplErrorKind.Input, exception.Message);
        }
        catch (Exception exception)
        {
            observation?.Fail(exception);
            return new ReplErrorResult(ReplErrorKind.Unexpected, $"Unexpected error: {exception.Message}");
        }

        try
        {
            var value = expressions.Evaluate(expression, isOpen ? currentInput : null);
            history.Push((HasCurrentInput, currentInput));
            currentInput = value;
            HasCurrentInput = true;
            observation?.Complete();
            return new ReplEvaluationResult(value);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            observation?.Fail(exception);
            return new ReplErrorResult(
                ReplErrorKind.Evaluation,
                CommandErrorFormatter.FormatEvaluationError(exception));
        }
    }

    private ReplResult Undo()
    {
        if (!history.TryPop(out var previous))
            return new ReplMessageResult("Nothing to undo.");

        HasCurrentInput = previous.HasInput;
        currentInput = previous.Value;
        return HasCurrentInput
            ? new ReplEvaluationResult(currentInput)
            : new ReplMessageResult("There is no current input.");
    }
}
