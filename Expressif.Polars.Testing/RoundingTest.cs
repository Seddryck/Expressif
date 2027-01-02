using global::Polars.CSharp;
using static Expressif.Polars.Testing.ArithmeticTest;

namespace Expressif.Polars.Testing;

public class RoundingTest
{
    [TestCase("ceiling")]
    [TestCase("floor")]
    [TestCase("integer")]
    [TestCase("round(0)")]
    [TestCase("round(1)")]
    [TestCase("round(2)")]
    [TestCase("round(28)")]
    [TestCase("clip(-1.25, 2.5)")]
    [TestCase("clip(2, -1)")]
    [TestCase("clip(1.5, 1.5)")]
    [TestCase("numeric-to-ceiling")]
    [TestCase("numeric-to-floor")]
    [TestCase("numeric-to-integer")]
    [TestCase("numeric-to-round(2)")]
    [TestCase("numeric-to-clip(-1, 1)")]
    [TestCase("multiply(0.5) | round(2) | add(1)")]
    [TestCase("round(1) | square-power")]
    public void Translate_DecimalValues_MatchesExpressif(string pipeline)
    {
        decimal?[] values = [-3.5m, -2.5m, -1.255m, -1.245m, -1.25m, -0.5m, 0, 0.5m, 1.25m, 1.245m, 1.255m, 2.5m, 3.5m, null];
        var bound = Bind(pipeline);
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<decimal?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("ceiling")]
    [TestCase("floor")]
    [TestCase("integer")]
    [TestCase("round(2)")]
    [TestCase("clip(-1.25, 1.25)")]
    public void Translate_IntegerInput_PreservesPrecision(string pipeline)
    {
        long?[] values = [long.MinValue, -9007199254740993, 0, 9007199254740993, long.MaxValue, null];
        var bound = Bind(pipeline, type: "integer");
        Assert.That(Project<long?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("round(27)")]
    [TestCase("round(28)")]
    [TestCase("ceiling")]
    [TestCase("floor")]
    [TestCase("integer")]
    public void Translate_FullScaleDecimal_MatchesExpressif(string pipeline)
    {
        decimal?[] values = [-1.5000000000000000000000000001m, 1.4999999999999999999999999999m,
            1.0000000000000000000000000005m, 1.0000000000000000000000000015m, null];
        var bound = Bind(pipeline, true, "numeric");
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<decimal?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("divide(3) | round(2)")]
    [TestCase("divide(3) | clip(-0.25, 0.25)")]
    [TestCase("divide(3) | ceiling")]
    public void Translate_AfterFloat64_ReportsApproximation(string pipeline)
    {
        decimal?[] values = [-1, 0, 1, null];
        var bound = Bind(pipeline, true);
        Assert.That(bound.UsesApproximateArithmetic, Is.True);
        Assert.That(Project<decimal?, double?>(bound, values), Is.EqualTo(Expected(pipeline, values).Select(x => (double?)(decimal?)x)));
    }

    [Test]
    public void Filter_RoundedAmount_UsesDecimalThreshold()
    {
        const string pipeline = "round(2) | greater-than(1.24)";
        decimal?[] values = [1.245m, 1.255m, null];
        using var input = Series.From("value", values);
        using var frame = DataFrame.FromColumns([input]);
        using var source = frame.Lazy();
        using var query = Bind(pipeline).Filter(source);
        using var result = query.Collect();
        using var column = result["value"];
        var expected = Expected(pipeline, values);
        Assert.That(expected, Is.EqualTo(new[] { false, true, false }));
        Assert.That(column.ToArray<decimal?>(), Is.EqualTo(values.Where((_, i) => expected[i] is true)));
    }

    [TestCase("round(-1)", "digits")]
    [TestCase("round(29)", "digits")]
    [TestCase("round(1.5)", "digits")]
    [TestCase("round(.value)", "digits", "integer")]
    [TestCase("clip(.value, 1)", "min")]
    [TestCase("clip(0, .value)", "max")]
    public void Translate_UnsupportedArgument_ReportsReason(string pipeline, string parameter, string type = "decimal")
        => Assert.That(() => Bind(pipeline, type: type), Throws.TypeOf<NotSupportedException>().With.Message.Contains(parameter));

    [Test]
    public void Translate_RoundingBeforePredicate_UsesEvenMidpoints()
    {
        const string pipeline = "round(0) | is-even";
        decimal?[] values = [-1.5m, -0.5m, 1.5m, 2.5m, 3.5m, 3.49m, null];
        var actual = Project<decimal?, bool>(Bind(pipeline), values);
        Assert.That(actual, Is.EqualTo(new[] { true, true, true, true, true, false, false }));
        Assert.That(actual, Is.EqualTo(Expected(pipeline, values)));
    }
}
