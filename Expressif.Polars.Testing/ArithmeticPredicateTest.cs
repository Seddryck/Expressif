using global::Polars.CSharp;
using static Expressif.Polars.Testing.ArithmeticTest;

namespace Expressif.Polars.Testing;

public class ArithmeticPredicateTest
{
    [TestCase("is-even")]
    [TestCase("even")]
    [TestCase("numeric-is-even")]
    [TestCase("is-odd")]
    [TestCase("odd")]
    [TestCase("numeric-is-odd")]
    [TestCase("is-divisible-by(3)")]
    [TestCase("divisible-by(-3)")]
    [TestCase("numeric-is-divisible-by(0.25)")]
    [TestCase("has-remainder(3, 1)")]
    [TestCase("has-remainder(3, -1)")]
    [TestCase("has-remainder(-3, 1)")]
    [TestCase("has-remainder(-3, -1)")]
    [TestCase("has-remainder(3, 0)")]
    [TestCase("has-remainder(3, 3)")]
    [TestCase("modulo(1.25, -0.25)")]
    [TestCase("numeric-is-modulo(1.25, 0.25)")]
    [TestCase("is-odd | is-false")]
    [TestCase("is-divisible-by(2) | is-false")]
    [TestCase("has-remainder(2, 1) | is-false")]
    [TestCase("add(0.25) | is-even")]
    [TestCase("square-power | has-remainder(3, 1)")]
    [TestCase("divide(0) | is-odd")]
    public void Translate_DecimalPredicate_MatchesExpressif(string pipeline)
    {
        decimal?[] values = [-7, -6, -4, -1.5m, -0.25m, 0, 0.25m, 1.5m, 4, 6, 7, null];
        var bound = Bind(pipeline);
        Assert.That(bound.UsesApproximateArithmetic, Is.False);
        Assert.That(Project<decimal?, bool>(bound, values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("is-even")]
    [TestCase("is-odd")]
    [TestCase("is-divisible-by(0.5)")]
    [TestCase("has-remainder(2, -1)")]
    [TestCase("has-remainder(2, 1)")]
    public void Translate_Int64Boundaries_MatchesExpressif(string pipeline)
    {
        long?[] values = [long.MinValue, -9007199254740993, 9007199254740993, long.MaxValue, null];
        Assert.That(Project<long?, bool>(Bind(pipeline, type: "integer"), values), Is.EqualTo(Expected(pipeline, values)));
    }

    [Test]
    public void Filter_NegatedRemainder_KeepsNullAndOppositeSign()
    {
        const string pipeline = "has-remainder(-3, -1) | is-false";
        int?[] values = [-4, -1, 0, 1, 4, null];
        using var input = Series.From("value", values);
        using var frame = DataFrame.FromColumns([input]);
        using var source = frame.Lazy();
        using var query = Bind(pipeline, type: "integer").Filter(source);
        using var result = query.Collect();
        using var column = result["value"];
        var expected = Expected(pipeline, values);
        Assert.That(column.ToArray<int?>(), Is.EqualTo(values.Where((_, i) => expected[i] is true)));
    }

    [TestCase("is-divisible-by(0.1)")]
    [TestCase("has-remainder(-0.1, -0.0000000000000000000000000001)")]
    [TestCase("is-odd")]
    public void Translate_FullScaleDecimal_MatchesExpressif(string pipeline)
    {
        decimal?[] values = [-0.3000000000000000000000000001m, 0.3m, 2.0000000000000000000000000001m, null];
        Assert.That(Project<decimal?, bool>(Bind(pipeline, type: "numeric"), values), Is.EqualTo(Expected(pipeline, values)));
    }

    [TestCase("is-divisible-by(0)")]
    [TestCase("has-remainder(0, 1)")]
    public void Translate_ZeroDivisor_RejectsRuntimeError(string pipeline)
    {
        Assert.That(() => Expected(pipeline, new[] { 1 }), Throws.TypeOf<DivideByZeroException>());
        Assert.That(() => Bind(pipeline), Throws.TypeOf<NotSupportedException>().With.Message.Contains("nonzero"));
    }

    [TestCase("is-divisible-by(.value)", "divisor")]
    [TestCase("has-remainder(.value, 1)", "modulus")]
    [TestCase("has-remainder(2, .value)", "remainder")]
    [TestCase("divide(3) | is-odd", "exact numeric")]
    public void Translate_UnsupportedInput_ReportsReason(string pipeline, string reason)
        => Assert.That(() => Bind(pipeline, true), Throws.TypeOf<NotSupportedException>().With.Message.Contains(reason));
}
