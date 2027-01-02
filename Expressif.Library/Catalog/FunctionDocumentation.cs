using System.Text.Json;
using System.Text.Json.Serialization;

namespace Expressif.Library.Catalog;

public sealed record FunctionDocumentation(
    string Name,
    bool IsPublic,
    string[] Aliases,
    string Scope,
    string Input,
    string Output,
    string Summary,
    FunctionParameterDocumentation[] Parameters,
    string[]? Examples = null,
    string? Behavior = null,
    bool Deprecated = false,
    string? Replacement = null,
    string? Sunset = null,
    bool ReplacementIsEquivalent = false,
    string? MigrationNotes = null,
    string Kind = "function",
    bool Incremental = false,
    FunctionAliasLifecycleDocumentation[]? DeprecatedAliases = null,
    FunctionTraversalDocumentation? Traversal = null,
    FunctionSemanticsDocumentation? Semantics = null,
    FunctionSchemaDocumentation? Schema = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ArrayEvaluationBehavior? ArrayEvaluationBehavior { get; init; }

    public string Namespace => Discovery.OperatorIdentity.NamespaceFromScope(Scope);
    public string CanonicalName => $"{Namespace}::{Name}";
}

public sealed record FunctionSchemaDocumentation(
    string? Input = null,
    string? Output = null,
    IReadOnlyDictionary<string, FunctionParameterSchemaDocumentation>? Parameters = null,
    string? Intrinsic = null,
    string? Nullability = null,
    string? Classification = null,
    string? DynamicReason = null,
    string[]? NullableWhen = null);

public sealed record FunctionParameterSchemaDocumentation(
    string? Input = null,
    string? Output = null,
    string? Combine = null);

public sealed record FunctionAliasLifecycleDocumentation(
    string Name,
    string Replacement,
    string Message,
    string? Sunset = null,
    bool ReplacementIsEquivalent = true);

public sealed record FunctionParameterDocumentation(
    string Name,
    string? Type,
    bool Optional,
    string Summary,
    bool Variadic = false,
    int MinimumCardinality = 1,
    string? Kind = null,
    ParameterOmissionDocumentation? Omission = null,
    ParameterEvaluationDocumentation? Evaluation = null,
    bool AllowsSpread = false)
{
    public string TypeOrKind => Type ?? Kind ?? "any";
}

public sealed record FunctionTraversalDocumentation(string Source, string Selection, string Summary);

public sealed record FunctionSemanticsDocumentation(string Cardinality, string Dependency, string Ordering);

public sealed record ParameterEvaluationDocumentation(
    string Frequency,
    string Summary,
    string? Source = null,
    string? Context = null);

[JsonConverter(typeof(ParameterOmissionModeJsonConverter))]
public enum ParameterOmissionMode
{
    Constant,
    EmptyVariadic,
    Absent,
    EnvironmentDerived,
}

public sealed record ParameterOmissionDocumentation(
    ParameterOmissionMode Mode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] JsonElement Value = default,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Source = null);

public sealed class ParameterOmissionModeJsonConverter : JsonConverter<ParameterOmissionMode>
{
    public override ParameterOmissionMode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetString() switch
        {
            "constant" => ParameterOmissionMode.Constant,
            "empty-variadic" => ParameterOmissionMode.EmptyVariadic,
            "absent" => ParameterOmissionMode.Absent,
            "environment-derived" => ParameterOmissionMode.EnvironmentDerived,
            var value => throw new JsonException($"Unsupported parameter omission mode '{value}'."),
        };

    public override void Write(Utf8JsonWriter writer, ParameterOmissionMode value, JsonSerializerOptions options)
        => writer.WriteStringValue(value switch
        {
            ParameterOmissionMode.Constant => "constant",
            ParameterOmissionMode.EmptyVariadic => "empty-variadic",
            ParameterOmissionMode.Absent => "absent",
            ParameterOmissionMode.EnvironmentDerived => "environment-derived",
            _ => throw new JsonException($"Unsupported parameter omission mode '{value}'."),
        });
}
