using System.CommandLine;
using Expressif.Cli.Abstractions;
using Expressif.Cli.Configuration;
using Expressif.Observability;

namespace Expressif.Cli.Application;

internal sealed class CliExtensions
{
    private readonly ICliExtension[] extensions;
    public IReadOnlyDictionary<string, CliSetting> Settings { get; }

    public CliExtensions(params ICliExtension[] extensions)
    {
        this.extensions = extensions;
        var settings = new Dictionary<string, CliSetting>(StringComparer.Ordinal);
        foreach (var setting in extensions.SelectMany(extension => extension.Settings))
        {
            var parts = setting.Key.Split('.');
            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace)
                || CliConfiguration.Commands.Contains(parts[0]) || CliConfiguration.Settings.Contains(parts[0])
                || !settings.TryAdd(setting.Key, setting))
                throw new ArgumentException($"Invalid or conflicting extension setting '{setting.Key}'.");
        }
        Settings = settings;
    }

    public void Configure(Command command)
    {
        var names = command.Options.SelectMany(option => option.Aliases.Append(option.Name)).ToHashSet();
        foreach (var option in extensions.SelectMany(extension => extension.Options(command.Name)))
        {
            foreach (var name in option.Aliases.Append(option.Name))
            {
                if (!names.Add(name))
                    throw new ArgumentException($"Conflicting option '{name}' on command '{command.Name}'.");
            }
            command.Options.Add(option);
        }
    }

    public CliSource? Bind(ParseResult result, CliInput input)
    {
        CliSource? source = null;
        foreach (var extension in extensions)
        {
            if (extension.Bind(result, input) is not { } candidate)
                continue;
            if (source is not null)
                throw new FormatException($"Conflicting input providers '{source.Name}' and '{candidate.Name}'.");
            source = candidate;
        }
        return source;
    }

    public CliObservation? Observe(CliExecution execution)
    {
        var observations = new List<IExpressionObservation>();
        foreach (var extension in extensions)
        {
            try
            {
                if (extension.Observe(execution) is { } observation)
                    observations.Add(observation);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                CliObservation.Report(exception);
            }
        }
        return observations.Count == 0 ? null : new CliObservation(observations);
    }
}

/// <summary>Activate all runtime observers together, isolating lifecycle failures from command execution.</summary>
internal sealed class CliObservation : IDisposable
{
    private readonly IReadOnlyList<IExpressionObservation> observations;
    private readonly IDisposable activation;
    private bool finished;

    public CliObservation(IReadOnlyList<IExpressionObservation> observations)
    {
        this.observations = observations;
        var observers = observations.Select(item => new ExistingObserver(item)).ToArray();
        activation = ExpressionObservers.Combine(observers)!.Create(ExpressionObservationStage.Evaluate)!.Activate();
    }

    public void Complete() => Finish(item => item.Complete());

    public void Fail(Exception exception) => Finish(item => item.Fail(exception));

    public void Dispose()
    {
        if (!finished)
            Fail(new OperationCanceledException("Execution ended before completion."));
        activation.Dispose();
        for (var index = observations.Count - 1; index >= 0; index--)
            Guard(observations[index].Dispose);
    }

    internal static void Report(Exception exception)
        => Console.Error.WriteLine($"CLI observer failed: {exception.Message}");

    private void Finish(Action<IExpressionObservation> callback)
    {
        if (finished)
            return;
        finished = true;
        foreach (var item in observations)
            Guard(() => callback(item));
    }

    private static void Guard(Action action)
    {
        try { action(); }
        catch (Exception exception) when (exception is not OutOfMemoryException) { Report(exception); }
    }

    private sealed class ExistingObserver(IExpressionObservation item) : IExpressionObserver
    {
        public IExpressionObservation Create(ExpressionObservationStage stage) => item;
    }
}
