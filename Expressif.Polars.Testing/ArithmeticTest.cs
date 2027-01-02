using Expressif.Bindings;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;
using global::Polars.CSharp;

namespace Expressif.Polars.Testing;

public class ArithmeticTest
{
    [TestCase("multiply(0.1) | multiply(0.1)")]
    [TestCase("divide(2) | divide(2)")]
    [TestCase("multiply(0.25) | add(0.001)")]
    [TestCase("numeric-to-add(2)")]
    [TestCase("greatest-common-divisor(17)")]
    [TestCase("lowest-common-multiple(17)")]
    [TestCase("power(4)")]
    [TestCase("square-power")]
    [TestCase("cube-power")]
    [TestCase("add(2)")]
    [TestCase("subtract(1.25, 2)")]
    [TestCase("add(0.5, -2)")]
    [TestCase("increment")]
    [TestCase("decrement")]
    [TestCase("multiply(-2.5)")]
    [TestCase("divide(2)")]
    [TestCase("divide(0)")]
    [TestCase("divide(-0.25)")]
    [TestCase("percent-change(20)")]
    [TestCase("percent-change(0)")]
    [TestCase("absolute")]
    [TestCase("oppose")]
    [TestCase("sign")]
    [TestCase("nth-root(0)")]
    [TestCase("greatest-common-divisor(12)")]
    [TestCase("greatest-common-divisor(0)")]
    [TestCase("least-common-multiple(-12)")]
    [TestCase("lowest-common-multiple(0)")]
    [TestCase("increment | multiply(3) | subtract(1) | divide(2)")]
    public void Translate_ExactArithmetic_MatchesExpressif(string pipeline)
    {
        decimal?[] values = [-12, -1.5m, 0, 4, 9, null];
        var bound = Bind(pipeline);
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<decimal?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("invert")]
    [TestCase("divide(3)")]
    [TestCase("percent-change(3)")]
    [TestCase("divide(3) | square-power")]
    [TestCase("divide(3) | cube-power")]
    [TestCase("divide(3) | power(4)")]
    [TestCase("nth-root(3)")]
    [TestCase("nth-root(4)")]
    [TestCase("square-root")]
    [TestCase("cube-root")]
    [TestCase("square-root | add(2)")]
    [TestCase("cube-root | multiply(0.5)")]
    [TestCase("square-root | divide(2)")]
    [TestCase("divide(3) | absolute")]
    public void Translate_ApproximateArithmetic_RequiresOptIn(string pipeline)
    {
        decimal?[] values = [-8, 0, 2, 9, null];
        Assert.That(() => Bind(pipeline), Throws.TypeOf<NotSupportedException>().With.Message.Contains("allowApproximateArithmetic"));
        var bound = Bind(pipeline, true);
        Assert.That(bound.UsesApproximateArithmetic, Is.True);
        var actual = Project<decimal?, double?>(bound, values);
        var expected = Expected(pipeline, values).Select(value => (double?)(decimal?)value).ToArray();
        Assert.That(actual, Is.EqualTo(expected).Within(1e-10));
    }

    [TestCase("multiply(0.5)")]
    [TestCase("divide(2)")]
    [TestCase("absolute")]
    [TestCase("oppose")]
    [TestCase("sign")]
    public void Translate_LargeInteger_PreservesPrecision(string pipeline)
    {
        long?[] values = [9007199254740993, -9007199254740993, null];
        var bound = Bind(pipeline, type: "integer");
        Assert.That(Project<long?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Translate_ApproximatePredicate_RecordsApproximation()
    {
        const string pipeline = "divide(3) | greater-than(2.5)";
        decimal?[] values = [7, 8, null];
        var bound = Bind(pipeline, true);
        Assert.That(bound.UsesApproximateArithmetic, Is.True);
        Assert.That(Project<decimal?, bool>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("greatest-common-divisor(24)")]
    [TestCase("lowest-common-multiple(24)")]
    public void Translate_CommonFactors_RejectNonInt32Rows(string pipeline)
    {
        decimal?[] values = [-48, 0, 3.25m, 2147483648m, -2147483649m, null];
        Assert.That(Project<decimal?, decimal?>(Bind(pipeline), values), Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Translate_OptInRetainsExactOperations()
    {
        const string pipeline = "add(0.25) | multiply(0.5) | divide(2)";
        long?[] values = [9007199254740993, -1, null];
        var bound = Bind(pipeline, true, "integer");
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<long?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Filter_DivisionByZero_PreservesRowCountForNullTest()
    {
        var bound = Bind("divide(0) | is-null", type: "integer");
        using var input = Series.From("value", new int?[] { null, 2, 4 });
        using var frame = DataFrame.FromColumns([input]);
        using var source = frame.Lazy();
        using var query = bound.Filter(source);
        using var result = query.Collect();
        using var column = result["value"];
        Assert.That(column.ToArray<int?>(), Is.EqualTo(new int?[] { null, 2, 4 }));
    }

    [TestCase("add(.value)")]
    [TestCase("add(1, 1.5)")]
    [TestCase("greatest-common-divisor(1.1)")]
    [TestCase("round(2)")]
    public void Translate_UnsupportedArithmetic_RejectsCall(string pipeline)
        => Assert.That(() => Bind(pipeline, true), Throws.TypeOf<NotSupportedException>());

    [Test]
    public void Translate_ArithmeticThenComparison_PreservesOrderAndNulls()
    {
        const string pipeline = "add(2) | multiply(3) | greater-than(10) | is-false";
        int?[] values = [-1, 0, 1, 2, null];
        var bound = Bind(pipeline, type: "integer");
        Assert.That(Project<int?, bool>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    internal static PolarsTranslation Bind(string pipeline, bool approximate = false, string type = "decimal")
    {
        var schema = new RecordLogicalSchema(new Dictionary<string, LogicalSchemaField>
        {
            ["value"] = new(new ScalarLogicalSchema(type, true)),
        }, false);
        var plan = LogicalPlannerFactory.Create().Build(ExpressionParser.Parse(".value | " + pipeline));
        return PolarsTranslator.Translate(LogicalSchemaAnalyzer.AnalyzePlan(plan, schema), schema, approximate);
    }

    internal static object?[] Expected<T>(string pipeline, T[] values)
    {
        var expression = new ExpressionFactory(new ExpressionBinder()).Create(".value | " + pipeline);
        return values.Select(value => expression.Evaluate(new Dictionary<string, object?> { ["value"] = value })).ToArray();
    }

    internal static TResult[] Project<T, TResult>(PolarsTranslation bound, T[] values)
    {
        using var input = Series.From("value", values);
        using var frame = DataFrame.FromColumns([input]);
        using var source = frame.Lazy();
        using var query = bound.Select(source, "result");
        using var result = query.Collect();
        using var column = result["result"];
        return column.ToArray<TResult>();
    }
}
