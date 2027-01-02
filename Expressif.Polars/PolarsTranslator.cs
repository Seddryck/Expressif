using Expressif.Planning;
using global::Polars.CSharp;
using static global::Polars.CSharp.Polars;

namespace Expressif.Polars;

/// <summary>Binds canonical calls against the original schema before allocating native resources.</summary>
public static class PolarsTranslator
{
    /// <exception cref="NotSupportedException">The plan cannot be translated with the declared types.</exception>
    public static PolarsTranslation Translate(AnalyzedLogicalPlan analyzed, RecordLogicalSchema declaredInput)
    {
        ArgumentNullException.ThrowIfNull(analyzed);
        ArgumentNullException.ThrowIfNull(declaredInput);

        var items = analyzed.Plan.Pipeline.Items;
        if (analyzed.Plan.Definitions.Count != 0 || items.Count == 0)
            throw new NotSupportedException("Expected a single field pipeline without definitions.");

        var steps = new List<Func<Expr, Expr>>();
        LogicalSchema declared = declaredInput;
        LogicalSchema inferred = analyzed.Analysis.Input;
        string? column = null;
        var index = 0;
        while (index < items.Count && items[index] is LogicalCall
        {
            ContextDepth: 0,
            Function: { CanonicalName: "record::field", Kind: "function" },
            Arguments: [{ IsSpread: false, Parameter.Name: "name", Value: LogicalLiteral { Type: "text", Value: string name } }],
        })
        {
            if (string.IsNullOrWhiteSpace(name) || name == "*" || (name.StartsWith('^') && name.EndsWith('$')))
                throw new NotSupportedException($"Expected a single literal column name, got '{name}'.");
            if (declared is not RecordLogicalSchema record || !record.Fields.TryGetValue(name, out var field))
                throw new NotSupportedException($"Unknown declared field '{name}'.");
            if (inferred is not RecordLogicalSchema input || !input.Fields.TryGetValue(name, out var analyzedField))
                throw new NotSupportedException($"Analysis does not establish field '{name}'.");
            declared = field.Schema;
            inferred = analyzedField.Schema;
            if (column is null)
                column = name;
            else
                steps.Add(value => value.Struct.Field(name));
            index++;
        }

        if (column is null)
            throw new NotSupportedException("Expected a top-level record field with a literal name.");
        if (declared is not ScalarLogicalSchema { Type: "integer" or "numeric" or "decimal" or "text" or "boolean" or "date" or "datetime" } scalar)
            throw new NotSupportedException("Unsupported field type. Expected a scalar column.");
        var type = scalar.Type;
        if (inferred is not ScalarLogicalSchema inputType || inputType.Type != type)
            throw new NotSupportedException($"Analysis disagrees with declared field type '{type}'.");

        for (; index < items.Count; index++)
        {
            if (items[index] is not LogicalCall { ContextDepth: 0, Function.Kind: "predicate" } call)
                throw new NotSupportedException($"Unsupported pipeline step {index + 1}. Expected a predicate.");
            steps.Add(BindPredicate(call, type));
            type = "boolean";
        }
        if (analyzed.Analysis.Diagnostics.Count != 0 || analyzed.Analysis.Output is not ScalarLogicalSchema output || output.Type != type)
            throw new NotSupportedException($"Analysis does not establish a '{type}' result.");
        return new PolarsTranslation(column, steps, output);
    }

    private static Func<Expr, Expr> BindPredicate(LogicalCall call, string type)
    {
        var op = call.Function.CanonicalName;
        if (call.Arguments.Count == 0)
        {
            if (op == "special::is-null" && type != "text")
                return value => value.IsNull();
            if (type == "boolean" && op == "boolean::is-true")
                return value => value.FillNull(false);
            if (type == "boolean" && op == "boolean::is-false")
            {
                return value =>
                {
                    using var negated = !value;
                    return negated.FillNull(false);
                };
            }
        }

        if (type is "integer" or "numeric" or "decimal" &&
            op is "numeric::is-greater-than" or "numeric::is-less-than" &&
            call.Arguments is [{ IsSpread: false, Parameter.Name: "reference", Value: LogicalLiteral { Type: "decimal", Value: decimal threshold } }])
        {
            return value =>
            {
                using var literal = Lit(threshold);
                using var comparison = op == "numeric::is-greater-than" ? value > literal : value < literal;
                // Expressif comparisons return false for null before any following negation.
                return comparison.FillNull(false);
            };
        }

        throw new NotSupportedException($"Unsupported predicate '{op}' or operands for '{type}'.");
    }
}
