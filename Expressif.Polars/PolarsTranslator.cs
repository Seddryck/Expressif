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
        return Translate(analyzed, declaredInput, allowApproximateArithmetic: false);
    }

    /// <summary>Allow Float64 arithmetic where an exact decimal translation is unavailable.</summary>
    public static PolarsTranslation Translate(AnalyzedLogicalPlan analyzed, RecordLogicalSchema declaredInput, bool allowApproximateArithmetic)
    {
        ArgumentNullException.ThrowIfNull(analyzed);
        ArgumentNullException.ThrowIfNull(declaredInput);

        var items = analyzed.Plan.Pipeline.Items;
        if (analyzed.Plan.Definitions.Count != 0 || items.Count == 0)
            throw new NotSupportedException("Expected a single field pipeline without definitions.");

        var steps = new List<Func<Expr, LazyFrame?, Expr>>();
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
                steps.Add((value, _) => value.Struct.Field(name));
            index++;
        }

        if (column is null)
            throw new NotSupportedException("Expected a top-level record field with a literal name.");
        if (declared is not ScalarLogicalSchema { Type: "integer" or "numeric" or "decimal" or "text" or "boolean" or "date" or "datetime" } scalar)
            throw new NotSupportedException("Unsupported field type. Expected a scalar column.");
        var type = scalar.Type;
        if (inferred is not ScalarLogicalSchema inputType || inputType.Type != type)
            throw new NotSupportedException($"Analysis disagrees with declared field type '{type}'.");

        var approximate = false;
        // The logical decimal schema has no physical scale. Allow up to the .NET decimal limit.
        var scale = type == "integer" ? 0 : 28;
        for (; index < items.Count; index++)
        {
            if (items[index] is not LogicalCall { ContextDepth: 0 } call)
                throw new NotSupportedException($"Unsupported pipeline step {index + 1}.");
            if (call.Function.Kind == "predicate")
            {
                var predicate = BindPredicate(call, type, approximate);
                steps.Add((value, _) => predicate(value));
                type = "boolean";
            }
            else if (call.Function.Kind == "function" && type is "integer" or "numeric" or "decimal")
            {
                if (!approximate && DecimalPower.Exponent(call) is { } exponent)
                {
                    var inputScale = scale;
                    steps.Add((value, source) => DecimalPower.Apply(value, source, inputScale, exponent));
                    scale = DecimalPower.ResultScale(inputScale, exponent);
                    type = "numeric";
                    continue;
                }

                var arithmetic = RoundingTranslation.TryBind(call, scale) ?? ArithmeticTranslation.Bind(call, approximate, scale);
                if (arithmetic.Approximate && !allowApproximateArithmetic)
                    throw new NotSupportedException($"'{call.Function.CanonicalName}' requires allowApproximateArithmetic for Float64 execution.");
                approximate |= arithmetic.Approximate;
                scale = arithmetic.Scale ?? scale;
                steps.Add((value, _) => arithmetic.Apply(value));
                type = "numeric";
            }
            else
            {
                throw new NotSupportedException($"Unsupported call '{call.Function.CanonicalName}' for '{type}'.");
            }
        }
        if (analyzed.Analysis.Diagnostics.Count != 0 || analyzed.Analysis.Output is not ScalarLogicalSchema output || output.Type != type)
            throw new NotSupportedException($"Analysis does not establish a '{type}' result.");
        return new PolarsTranslation(column, steps, output, approximate);
    }

    internal static decimal NumericLiteral(LogicalArgument argument, string name)
        => argument is { IsSpread: false, Value: LogicalLiteral { Type: "decimal", Value: decimal number } } && argument.Parameter.Name == name
            ? number : throw new NotSupportedException($"Expected a numeric literal for '{name}'.");

    private static Func<Expr, Expr> BindPredicate(LogicalCall call, string type, bool approximate)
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

        if (type is "integer" or "numeric" or "decimal" &&
            op is "numeric::is-even" or "numeric::is-odd" or "numeric::is-divisible-by" or "numeric::has-remainder")
        {
            if (approximate)
                throw new NotSupportedException($"Predicate '{op}' requires exact numeric input.");
            return ArithmeticPredicate.Bind(call);
        }

        throw new NotSupportedException($"Unsupported predicate '{op}' or operands for '{type}'.");
    }
}
