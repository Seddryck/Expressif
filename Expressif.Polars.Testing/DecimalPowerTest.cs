using global::Polars.CSharp;
using static Expressif.Polars.Testing.ArithmeticTest;

namespace Expressif.Polars.Testing;

public class DecimalPowerTest
{
    [TestCase("square-power")]
    [TestCase("cube-power")]
    [TestCase("power(0)")]
    [TestCase("power(1)")]
    [TestCase("power(2.0)")]
    [TestCase("power(5)")]
    [TestCase("power(6)")]
    [TestCase("power(7)")]
    [TestCase("power(17)")]
    [TestCase("power(32)")]
    [TestCase("square-power | cube-power")]
    public void Translate_DecimalPower_MatchesRuntimeExactly(string pipeline)
    {
        decimal?[] values = [-1.25m, -1, 0, 0.1m, 1, 1.125m, null];
        var bound = Bind(pipeline);
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<decimal?, decimal?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("square-power", 123456789, "15241578750190521")]
    [TestCase("cube-power", -1234567, "-1881672302290562263")]
    [TestCase("power(2)", 123456789, "15241578750190521")]
    [TestCase("power(20)", 9, "12157665459056928801")]
    public void Translate_BeyondDoublePrecision_BothBackendsMatchKnownProduct(string pipeline, int input, string product)
    {
        int?[] values = [input, null];
        decimal?[] expected = [decimal.Parse(product, System.Globalization.CultureInfo.InvariantCulture), null];
        Assert.That(Expected(pipeline, values), Is.EqualTo(expected));
        var bound = Bind(pipeline, true, "integer");
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<int?, decimal?>(bound, values), Is.EqualTo(expected));
        Assert.That(Project<decimal?, decimal?>(Bind(pipeline), [input, null]), Is.EqualTo(expected));
    }

    [TestCase("power(2147483649)")]
    [TestCase("power(4294967296)")]
    public void Translate_ExponentBeyondInt32_PreservesParity(string pipeline)
    {
        int?[] values = [-1, 0, 1, null];
        Assert.That(Project<int?, decimal?>(Bind(pipeline, type: "integer"), values), Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Translate_HighPrecisionFraction_RetainsExactDigits()
    {
        const string pipeline = "square-power";
        decimal?[] values = [1.00000000000001m, -0.12345678901234m, null];
        var actual = Project<decimal?, decimal?>(Bind(pipeline), values);
        Assert.That(actual[0], Is.EqualTo(1.0000000000000200000000000001m));
        Assert.That(actual, Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Translate_PowerBeforeComparison_PreservesPrecision()
    {
        const string pipeline = "power(2) | greater-than(15241578750190520)";
        decimal?[] values = [123456789m, 123456788m, null];
        var actual = Project<decimal?, bool>(Bind(pipeline), values);
        Assert.That(actual, Is.EqualTo(new[] { true, false, false }));
        Assert.That(actual, Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void CreateExpression_WithoutFrame_UsesDecimalArithmetic()
    {
        using var expression = Bind("cube-power").CreateExpression();
        using var input = Series.From("value", new decimal?[] { -1.25m, null });
        using var frame = DataFrame.FromColumns([input]);
        using var projection = expression.Alias("answer");
        using var result = frame.Select(projection);
        using var column = result["answer"];
        Assert.That(column.ToArray<decimal?>(), Is.EqualTo(new decimal?[] { -1.953125m, null }));
    }

    [TestCase("power(-2)")]
    [TestCase("power(0.5)")]
    public void Translate_NonIntegralOrNegativePower_StillRequiresOptIn(string pipeline)
    {
        decimal?[] values = [0.25m, 1, 4, null];
        Assert.That(() => Bind(pipeline), Throws.TypeOf<NotSupportedException>());
        var bound = Bind(pipeline, true);
        Assert.That(bound.UsesApproximateArithmetic, Is.True);
        Assert.That(Project<decimal?, double?>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }
}
