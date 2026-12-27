using DubUrl.QueryModel;
using Expressif.Bindings;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;

namespace Expressif.Sql.Testing;

public class PredicateTranslatorTest
{
    private const string Source = ".amount | greater-than(100)";
    private static readonly RecordLogicalSchema Declared = Schema("amount", "decimal");

    [TestCase(Source)]
    [TestCase(".amount | is-greater-than(100)")]
    public void Translate_AliasAndCanonicalName_ReturnSameParameterizedComparison(string text)
    {
        var result = Translate(text, Declared);
        var expected = new IsTrue(new Comparison(new Column("amount"), ComparisonOperator.GreaterThan, new Parameter("threshold")));

        Assert.That(result.Predicate, Is.EqualTo(expected));
        Assert.That(result.Bindings.Keys, Is.EqualTo(new[] { "threshold" }));
        Assert.That(result.Bindings["threshold"], Is.TypeOf<decimal>().And.EqualTo(100m));
    }

    [TestCase("integer")]
    [TestCase("decimal")]
    [TestCase("numeric")]
    public void Translate_DeclaredNumericField_PreservesColumnAndBindsDecimalSeparately(string type)
    {
        var schema = Schema("price", type);
        var first = Translate(".price | greater-than(12.50)", schema);
        var second = Translate(".price | greater-than(25)", schema);

        Assert.That(first.Predicate, Is.EqualTo(new IsTrue(new Comparison(
            new Column("price"), ComparisonOperator.GreaterThan, new Parameter("threshold")))));
        Assert.That(second.Predicate, Is.EqualTo(first.Predicate));
        Assert.That(first.Bindings["threshold"], Is.EqualTo(12.50m));
        Assert.That(second.Bindings["threshold"], Is.EqualTo(25m));
    }

    [Test]
    public void Translate_Negation_WrapsExplicitTruthAndReusesOneBinding()
    {
        var once = Translate(Source + " | is-false", Declared);
        var twice = Translate(Source + " | is-false | is-false", Declared);
        var comparison = new Comparison(new Column("amount"), ComparisonOperator.GreaterThan, new Parameter("threshold"));

        Assert.That(once.Predicate, Is.EqualTo(new Not(new IsTrue(comparison))));
        Assert.That(twice.Predicate, Is.EqualTo(new Not(once.Predicate)));
        Assert.That(twice.Bindings, Has.Count.EqualTo(1));
        Assert.That(twice.Bindings["threshold"], Is.EqualTo(100m));
    }

    [TestCase(Source, false, false, true, false)]
    [TestCase(Source + " | is-false", true, true, false, true)]
    [TestCase(Source + " | is-false | is-false", false, false, true, false)]
    public void Translate_BoundariesAndNull_AgreeWithExpressif(string text, params bool[] expected)
    {
        var translated = Translate(text, Declared);
        var expression = new ExpressionFactory(new ExpressionBinder()).Create(text);
        decimal?[] amounts = [99m, 100m, 101m, null];
        for (var i = 0; i < amounts.Length; i++)
        {
            var row = new Dictionary<string, object?> { ["amount"] = amounts[i] };
            var evaluated = expression.Evaluate(row);
            Assert.That(evaluated, Is.EqualTo(expected[i]), $"Expressif on row {i}");
            Assert.That(Evaluate(translated.Predicate, row, translated.Bindings), Is.EqualTo(evaluated), $"QueryModel on row {i}");
        }
    }

    [TestCase(".unknown | greater-than(100)", "decimal", "Unknown field")]
    [TestCase(Source, "text", "coercion")]
    [TestCase(".amount | less-than(100)", "decimal", "operator")]
    [TestCase(".amount | length | greater-than(100)", "decimal", "operator")]
    [TestCase(".amount | greater-than(.amount)", "decimal", "operand")]
    [TestCase(".amount", "decimal", "numeric predicate")]
    [TestCase(Source + " | is-true", "decimal", "negation")]
    public void Translate_UnsupportedPlans_ReportTheReason(string text, string type, string reason)
        => Assert.That(() => Translate(text, Schema("amount", type)),
            Throws.TypeOf<NotSupportedException>().With.Message.Contains(reason));

    [Test]
    public void Translate_InferredField_RequiresAnExplicitDeclaration()
    {
        var openSchema = new RecordLogicalSchema(new Dictionary<string, LogicalSchemaField>());
        Assert.That(() => Translate(Source, openSchema), Throws.TypeOf<NotSupportedException>().With.Message.Contains("Unknown field"));
    }

    [Test]
    public void Translate_NonBooleanAnalysis_IsRejected()
    {
        var analyzed = Analyze(Source, Declared);
        var invalid = analyzed with { Analysis = analyzed.Analysis with { Output = new ScalarLogicalSchema("decimal") } };
        Assert.That(() => PredicateTranslator.Translate(invalid, Declared), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Translate_MismatchedAnalyzedFieldType_IsRejected()
    {
        var analyzed = Analyze(Source, Schema("amount", "integer"));
        Assert.That(() => PredicateTranslator.Translate(analyzed, Declared), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Translate_AnalysisWithDiagnostics_IsRejected()
    {
        var analyzed = Analyze(Source, Declared);
        var diagnostic = new SchemaAnalysisDiagnostic("conflict", "plan.input", "Conflicting field types.");
        var invalid = analyzed with { Analysis = analyzed.Analysis with { Diagnostics = [diagnostic] } };
        Assert.That(() => PredicateTranslator.Translate(invalid, Declared), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Translate_OuterContextField_IsRejected()
    {
        var analyzed = Analyze(Source, Declared);
        var items = analyzed.Plan.Pipeline.Items;
        var outer = ((LogicalCall)items[0]) with { ContextDepth = 1 };
        var plan = new LogicalPlan(new LogicalPipeline([outer, items[1]]));
        Assert.That(() => PredicateTranslator.Translate(analyzed with { Plan = plan }, Declared),
            Throws.TypeOf<NotSupportedException>().With.Message.Contains("top-level"));
    }

    private static RecordLogicalSchema Schema(string name, string type) => new(
        new Dictionary<string, LogicalSchemaField> { [name] = new(new ScalarLogicalSchema(type, true)) }, false);

    private static AnalyzedLogicalPlan Analyze(string text, RecordLogicalSchema schema)
    {
        var plan = LogicalPlannerFactory.Create().Build(ExpressionParser.Parse(text));
        return LogicalSchemaAnalyzer.AnalyzePlan(plan, schema);
    }

    private static PredicateTranslation Translate(string text, RecordLogicalSchema schema)
        => PredicateTranslator.Translate(Analyze(text, schema), schema);

    // Evaluate only the supported nodes. A comparison can yield unknown until IsTrue consumes it.
    private static bool? Evaluate(Predicate predicate, IReadOnlyDictionary<string, object?> row, IReadOnlyDictionary<string, object?> bindings)
        => predicate switch
        {
            Not not => !Evaluate(not.Operand, row, bindings),
            IsTrue truth => Evaluate(truth.Operand, row, bindings) is true,
            Comparison { Left: Column column, Operator: ComparisonOperator.GreaterThan, Right: Parameter parameter }
                => row[column.Name] is decimal amount ? amount > (decimal)bindings[parameter.Name]! : null,
            _ => throw new AssertionException($"Unexpected predicate {predicate}."),
        };
}
