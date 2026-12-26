using DubUrl.QueryModel;
using Expressif.Planning;

namespace Expressif.QueryModel.Testing;

/// <summary>A deliberately small translation example. The caller owns the declared input schema.</summary>
internal static class PredicateTranslator
{
    internal sealed record Translation(Predicate Predicate, IReadOnlyList<KeyValuePair<string, object?>> Bindings);

    public static Translation Translate(AnalyzedLogicalPlan analyzed, RecordLogicalSchema declared)
    {
        if (analyzed.Plan.Definitions.Count != 0 ||
            analyzed.Plan.Pipeline.Items is not [LogicalCall field, LogicalCall comparison, ..])
            throw new NotSupportedException("Expected a single declared record field followed by a numeric predicate.");

        var column = BindField(field, declared);
        var threshold = ReadThreshold(comparison);
        ValidateAnalysis(analyzed.Analysis, column);
        var parameter = new Parameter("threshold");
        Predicate result = new IsTrue(new Comparison(column, ComparisonOperator.GreaterThan, parameter));
        foreach (var item in analyzed.Plan.Pipeline.Items.Skip(2))
        {
            if (item is not LogicalCall { Function.CanonicalName: "boolean::is-false", Arguments.Count: 0, ContextDepth: 0 })
                throw new NotSupportedException("Only Boolean negation may follow the numeric comparison.");
            result = new Not(result);
        }

        return new(result, [new(parameter.Name, threshold)]);
    }

    private static Column BindField(LogicalCall field, RecordLogicalSchema declared)
    {
        if (field is not { ContextDepth: 0, Function.CanonicalName: "record::field",
            Arguments: [{ IsSpread: false, Value: LogicalLiteral { Type: "text", Value: string name } }] })
            throw new NotSupportedException("Expected a declared record field with a literal name.");
        if (!declared.Fields.TryGetValue(name, out var column))
            throw new NotSupportedException($"Unknown field '{name}'.");
        if (column.Schema is not ScalarLogicalSchema { Type: "decimal" or "integer" or "numeric" })
            throw new NotSupportedException($"Unsupported coercion of '{name}' to a numeric column.");
        return new Column(name);
    }

    private static decimal ReadThreshold(LogicalCall comparison)
        => comparison is { ContextDepth: 0, Function.CanonicalName: "numeric::is-greater-than",
            Function.Kind: "predicate", Arguments: [{ IsSpread: false, Parameter.Name: "reference",
                Value: LogicalLiteral { Type: "decimal", Value: decimal threshold } }] }
            ? threshold
            : throw new NotSupportedException($"Unsupported operator or operand '{comparison.Function.CanonicalName}'.");

    private static void ValidateAnalysis(SchemaAnalysis analysis, Column column)
    {
        if (analysis.Output is not ScalarLogicalSchema { Type: "boolean" } ||
            analysis.Input is not RecordLogicalSchema input || !input.Fields.ContainsKey(column.Name) ||
            analysis.Diagnostics.Count != 0)
            throw new NotSupportedException("Analysis does not establish a Boolean result for the declared input.");
    }
}
