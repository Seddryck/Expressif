using DubUrl.QueryModel;
using Expressif.Planning;

namespace Expressif.Sql;

/// <summary>
/// Translates supported canonical Expressif calls into QueryModel predicates.
/// </summary>
public static class PredicateTranslator
{
    /// <summary>
    /// Translates a declared numeric field, a greater-than comparison with a decimal literal,
    /// and any following Boolean negations.
    /// </summary>
    /// <param name="analyzed">The logical plan analyzed with the declared input schema.</param>
    /// <param name="declaredInput">The caller's schema, before analysis infers additional field requirements.</param>
    /// <exception cref="NotSupportedException">The plan cannot be translated with the declared field types.</exception>
    public static PredicateTranslation Translate(AnalyzedLogicalPlan analyzed, RecordLogicalSchema declaredInput)
    {
        ArgumentNullException.ThrowIfNull(analyzed);
        ArgumentNullException.ThrowIfNull(declaredInput);

        var plan = analyzed.Plan;
        if (plan.Definitions.Count != 0 ||
            plan.Pipeline.Items is not [LogicalCall field, LogicalCall comparison, ..])
            throw new NotSupportedException("Expected a declared record field followed by a numeric predicate.");

        var (column, type) = BindField(field, declaredInput);
        var threshold = ReadThreshold(comparison);
        ValidateAnalysis(analyzed.Analysis, column, type);

        var parameter = new Parameter("threshold");
        // Expressif compares null as false. Normalize SQL unknown before applying any negation.
        Predicate predicate = new IsTrue(new Comparison(column, ComparisonOperator.GreaterThan, parameter));
        foreach (var item in plan.Pipeline.Items.Skip(2))
        {
            if (item is not LogicalCall
                {
                    Function: { CanonicalName: "boolean::is-false", Kind: "predicate" },
                    Arguments.Count: 0,
                    ContextDepth: 0,
                })
                throw new NotSupportedException("Only Boolean negation may follow the numeric comparison.");
            predicate = new Not(predicate);
        }

        return new PredicateTranslation(predicate, parameter, threshold);
    }

    private static (Column Column, string Type) BindField(LogicalCall field, RecordLogicalSchema declared)
    {
        if (field is not
            {
                ContextDepth: 0,
                Function: { CanonicalName: "record::field", Kind: "function" },
                Arguments: [{ IsSpread: false, Parameter.Name: "name", Value: LogicalLiteral { Type: "text", Value: string name } }],
            } || string.IsNullOrWhiteSpace(name))
            throw new NotSupportedException("Expected a top-level record field with a literal name.");
        if (!declared.Fields.TryGetValue(name, out var column))
            throw new NotSupportedException($"Unknown field '{name}'.");
        if (column.Schema is not ScalarLogicalSchema { Type: "decimal" or "integer" or "numeric" } scalar)
            throw new NotSupportedException($"Unsupported coercion of '{name}' to a numeric column.");
        return (new Column(name), scalar.Type);
    }

    private static decimal ReadThreshold(LogicalCall comparison)
        => comparison is
            {
                ContextDepth: 0,
                Function: { CanonicalName: "numeric::is-greater-than", Kind: "predicate" },
                Arguments: [{ IsSpread: false, Parameter.Name: "reference", Value: LogicalLiteral { Type: "decimal", Value: decimal threshold } }],
            }
            ? threshold
            : throw new NotSupportedException($"Unsupported operator or operand '{comparison.Function.CanonicalName}'.");

    private static void ValidateAnalysis(SchemaAnalysis analysis, Column column, string declaredType)
    {
        if (analysis.Output is not ScalarLogicalSchema { Type: "boolean" } ||
            analysis.Input is not RecordLogicalSchema input ||
            !input.Fields.TryGetValue(column.Name, out var field) ||
            field.Schema is not ScalarLogicalSchema scalar ||
            scalar.Type != declaredType ||
            analysis.Diagnostics.Count != 0)
            throw new NotSupportedException("Analysis does not establish a Boolean result for the declared input.");
    }
}
