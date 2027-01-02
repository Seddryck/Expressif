using Expressif.Bindings;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;
using global::Polars.CSharp;

namespace Expressif.Polars.Testing;

public class PolarsTranslatorTest
{
    [TestCase(".value | greater-than(12.5)")]
    [TestCase(".value | is-greater-than(12.5) | is-false")]
    [TestCase(".value | less-than(13) | is-false | is-false")]
    [TestCase(".value | is-null")]
    public void Translate_IntegerAndDecimalLiteral_AgreesWithExpressif(string source)
        => Compare<int?, bool>(source, "integer", [12, 13, null, -1]);

    [Test]
    public void Translate_Decimal_AgreesWithExpressif()
        => Compare<decimal?, bool>(".value | greater-than(12.50)", "decimal", [12.49m, 12.50m, 12.51m, null]);

    [TestCase(".value | is-true")]
    [TestCase(".value | is-false")]
    public void Translate_NullableBoolean_AgreesWithExpressif(string source)
        => Compare<bool?, bool>(source, "boolean", [true, false, null]);

    [Test]
    public void Translate_Text_AgreesWithExpressif()
        => Compare<string?, string?>(".value", "text", ["été", "", null]);

    [Test]
    public void Translate_DateTime_AgreesWithExpressif()
        => Compare<DateTime, DateTime>(".value", "datetime", [new DateTime(2024, 2, 29, 13, 30, 0)]);

    [Test]
    public void Translate_NestedField_AgreesWithExpressif()
    {
        const string source = ".item.value";
        var schema = Schema("item", Schema("value", new ScalarLogicalSchema("text")));
        var bound = Translate(source, schema);
        var item = new { value = "blue" };
        using var frame = DataFrame.FromColumns(new { item = new[] { item } });
        using var lazy = frame.Lazy();
        using var query = bound.Select(lazy, "color");
        using var result = query.Collect();
        using var colors = result["color"];
        var row = new Dictionary<string, object?> { ["item"] = new Dictionary<string, object?> { ["value"] = item.value } };
        Assert.That(colors.GetValue<string>(0), Is.EqualTo(Evaluate(source, row)));
    }

    [Test]
    public void Filter_DifferentThresholds_SelectDifferentRows()
    {
        var schema = Schema("amount", new ScalarLogicalSchema("integer"));
        using var amounts = Series.From("amount", new[] { 12, 13, 14 });
        using var frame = DataFrame.FromColumns([amounts]);
        foreach (var threshold in new[] { 12, 13 })
        {
            var bound = Translate($".amount | greater-than({threshold})", schema);
            using var lazy = frame.Lazy();
            using var filtered = bound.Filter(lazy);
            using var result = filtered.Collect();
            using var column = result["amount"];
            Assert.That(column.ToArray<int>(), Is.EqualTo(Enumerable.Range(threshold + 1, 14 - threshold)));
        }
    }

    [TestCase(".missing", "integer", "Unknown")]
    [TestCase(".value | greater-than(1)", "text", "disagrees")]
    [TestCase(".value | greater-than(.value)", "integer", "Unsupported")]
    [TestCase(".value | length", "text", "Unsupported")]
    [TestCase(".value | is-null", "text", "Unsupported")]
    [TestCase("42", "integer", "top-level")]
    public void Translate_UnsupportedPlan_ReportsReason(string source, string type, string reason)
        => Assert.That(() => Translate(source, Schema("value", new ScalarLogicalSchema(type))),
            Throws.TypeOf<NotSupportedException>().With.Message.Contains(reason));

    [Test]
    public void Translate_MismatchedAnalysis_RejectsPlan()
    {
        var schema = Schema("value", new ScalarLogicalSchema("integer"));
        var analyzed = Analyze(".value", schema);
        var invalid = analyzed with { Analysis = analyzed.Analysis with { Output = new ScalarLogicalSchema("text") } };
        Assert.That(() => PolarsTranslator.Translate(invalid, schema), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Translate_LargeInteger_DoesNotRoundThroughDouble()
        => Compare<long, bool>(".value | greater-than(9007199254740992.5)", "integer", [9007199254740992L, 9007199254740993L]);

    [Test]
    public void Filter_NonBooleanProjection_RejectsPlan()
    {
        var bound = Translate(".value", Schema("value", new ScalarLogicalSchema("text")));
        using var frame = DataFrame.FromColumns(new { value = new[] { "red" } });
        using var lazy = frame.Lazy();
        Assert.That(() => bound.Filter(lazy), Throws.TypeOf<NotSupportedException>().With.Message.Contains("Boolean"));
    }

    [Test]
    public void Translate_InferredField_RequiresDeclaration()
    {
        var schema = new RecordLogicalSchema(new Dictionary<string, LogicalSchemaField>());
        Assert.That(() => Translate(".missing | greater-than(1)", schema),
            Throws.TypeOf<NotSupportedException>().With.Message.Contains("Unknown declared field"));
    }

    [Test]
    public void Readme_ReuseBinding_FiltersAndProjects()
    {
        var schema = new RecordLogicalSchema(new Dictionary<string, LogicalSchemaField>
        {
            ["amount"] = new(new ScalarLogicalSchema("integer", true)),
        }, false);
        var syntax = ExpressionParser.Parse(".amount | greater-than(12.5) | is-false");
        var plan = LogicalPlannerFactory.Create().Build(syntax);
        var analyzed = LogicalSchemaAnalyzer.AnalyzePlan(plan, schema);
        var bound = PolarsTranslator.Translate(analyzed, schema);

        using var amounts = Series.From("amount", new int?[] { 12, 13, null });
        using var frame = DataFrame.FromColumns([amounts]);
        using var source = frame.Lazy();
        using var filtered = bound.Filter(source);
        using var rows = filtered.Collect(); // 12 and null

        using var second = frame.Lazy();
        using var projected = bound.Select(second, "keep");
        using var flags = projected.Collect(); // true, false, true
        using var keep = flags["keep"];
        using var selected = rows["amount"];
        Assert.That(keep.ToArray<bool>(), Is.EqualTo(new[] { true, false, true }));
        Assert.That(selected.ToArray<int?>(), Is.EqualTo(new int?[] { 12, null }));
    }

    private static void Compare<TInput, TOutput>(string source, string type, TInput[] values)
    {
        var bound = Translate(source, Schema("value", new ScalarLogicalSchema(type, true)));
        using var input = Series.From("value", values);
        using var frame = DataFrame.FromColumns([input]);
        using var lazy = frame.Lazy();
        using var query = bound.Select(lazy, "answer");
        using var result = query.Collect();
        using var column = result["answer"];
        var expected = values.Select(value => Evaluate(source, new Dictionary<string, object?> { ["value"] = value })).ToArray();
        Assert.That(column.ToArray<TOutput>(), Is.EqualTo(expected));
    }

    private static object? Evaluate(string source, Dictionary<string, object?> row)
        => new ExpressionFactory(new ExpressionBinder()).Create(source).Evaluate(row);

    private static RecordLogicalSchema Schema(string name, LogicalSchema type)
        => new(new Dictionary<string, LogicalSchemaField> { [name] = new(type) }, false);

    private static AnalyzedLogicalPlan Analyze(string source, RecordLogicalSchema schema)
        => LogicalSchemaAnalyzer.AnalyzePlan(LogicalPlannerFactory.Create().Build(ExpressionParser.Parse(source)), schema);

    private static PolarsTranslation Translate(string source, RecordLogicalSchema schema)
        => PolarsTranslator.Translate(Analyze(source, schema), schema);
}
