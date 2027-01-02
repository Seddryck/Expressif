using Expressif.Cli.Abstractions;
using Expressif.Observability;

namespace Expressif.OpenLineage.Cli;

public sealed class OpenLineageExtension : ICliExtension
{
    public CliExtensionDescriptor Descriptor { get; } = new("openlineage", "Report execution events to OpenLineage.", EnabledByDefault: true);

    private static readonly string[] LineageSettings = ["url", "endpoint", "api-key", "namespace", "job-name", "disabled", "function-metrics", "flow-decisions"];
    private static readonly HashSet<string> BooleanLineageSettings = new(StringComparer.Ordinal)
    {
        "disabled", "function-metrics", "flow-decisions",
    };

    public IEnumerable<CliSetting> Settings => LineageSettings.Select(setting => new CliSetting(
        "openlineage." + setting,
        setting switch
        {
            "endpoint" => "api/v1/lineage",
            "namespace" => "expressif",
            "disabled" or "function-metrics" or "flow-decisions" => "false",
            _ => string.Empty,
        },
        value => ValidateLineageValue(setting, value),
        "OPENLINEAGE_" + setting.Replace('-', '_').ToUpperInvariant(),
        BooleanLineageSettings.Contains(setting),
        setting == "api-key"));

    private static string ValidateLineageValue(string setting, string value)
    {
        if (BooleanLineageSettings.Contains(setting))
        {
            if (bool.TryParse(value, out var enabled))
                return enabled ? "true" : "false";
            throw new FormatException($"Configuration openlineage.{setting} must be true or false.");
        }
        if (string.IsNullOrWhiteSpace(value))
            throw new FormatException($"Configuration openlineage.{setting} must not be blank. Use config unset to remove it.");
        if (setting == "url" && (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https")))
            throw new FormatException("Configuration openlineage.url must be an absolute HTTP or HTTPS URL.");
        if (setting == "endpoint" && (Uri.TryCreate(value.TrimStart('/'), UriKind.Absolute, out _) || value.StartsWith("//", StringComparison.Ordinal)))
            throw new FormatException("Configuration openlineage.endpoint must be a relative path.");
        return value;
    }

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(5) };

    public IExpressionObservation? Observe(CliExecution execution)
    {
        try
        {
            var sourcePath = execution.SourcePath;
            if (execution.GetSetting("openlineage.disabled") == "true")
                return null;
            var url = execution.GetSetting("openlineage.url");
            if (string.IsNullOrWhiteSpace(url))
                return null;
            var inputs = IsDataFile(sourcePath, execution.Reader ?? execution.Format)
                ? new[] { OpenLineageDataset.FromFile(sourcePath!) }
                : [];
            var options = new OpenLineageOptions
            {
                Expression = execution.Expression,
                Namespace = execution.GetSetting("openlineage.namespace"),
                JobName = execution.GetSetting("openlineage.job-name") is { Length: > 0 } name ? name : execution.Command,
                Inputs = inputs,
                FunctionMetrics = execution.GetSetting("openlineage.function-metrics") == "true",
                FlowDecisions = execution.GetSetting("openlineage.flow-decisions") == "true",
            };
            var transport = new HttpOpenLineageTransport(Client, new Uri(url),
                execution.GetSetting("openlineage.endpoint"), execution.GetSetting("openlineage.api-key"));
            return new OpenLineageObserver(options, transport, Report).Create(ExpressionObservationStage.Evaluate);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Report(exception);
            return null;
        }
    }

    private static bool IsDataFile(string? path, string? format)
        => !string.IsNullOrWhiteSpace(path) && (format is not null
            || Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase));

    private static void Report(Exception exception)
        => Console.Error.WriteLine($"OpenLineage reporting failed: {exception.Message}");
}
