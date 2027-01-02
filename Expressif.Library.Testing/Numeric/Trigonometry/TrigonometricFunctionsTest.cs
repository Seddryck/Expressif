using Expressif.Library.Numeric.Trigonometry;
using Expressif.Testing.Conformance;
using Expressif.Values.Casters;

namespace Expressif.Testing.Numeric.Trigonometry;

public class TrigonometricFunctionsTest
{
    private static decimal? Numeric(object? value)
        => value is not null && new NumericCaster().TryCast(value, out var number) ? number : null;

    private static void AssertResult(decimal? actual, decimal? expected)
    {
        if (expected is decimal number)
            Assert.That(actual, Is.EqualTo(number).Within(0.000000000001m * Math.Max(1m, Math.Abs(number))));
        else
            Assert.That(actual, Is.Null);
    }

    [Conformance]
    public void Sin_Evaluate(object? value, decimal? expected)
        => AssertResult(new Sin().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Cos_Evaluate(object? value, decimal? expected)
        => AssertResult(new Cos().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Tan_Evaluate(object? value, decimal? expected)
        => AssertResult(new Tan().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Asin_Evaluate(object? value, decimal? expected)
        => AssertResult(new Asin().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Acos_Evaluate(object? value, decimal? expected)
        => AssertResult(new Acos().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Atan_Evaluate(object? value, decimal? expected)
        => AssertResult(new Atan().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Atan2_Evaluate(object? value, object? x, decimal? expected)
        => AssertResult(new Atan2(() => Numeric(x)).Evaluate(Numeric(value)), expected);

    [Conformance]
    public void ToRadians_Evaluate(object? value, decimal? expected)
        => AssertResult(new ToRadians().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void ToDegrees_Evaluate(object? value, decimal? expected)
        => AssertResult(new ToDegrees().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Sinh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Sinh().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Cosh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Cosh().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Tanh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Tanh().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Asinh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Asinh().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Acosh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Acosh().Evaluate(Numeric(value)), expected);

    [Conformance]
    public void Atanh_Evaluate(object? value, decimal? expected)
        => AssertResult(new Atanh().Evaluate(Numeric(value)), expected);

    [Test]
    public void Evaluate_DecimalDomainBoundaries_ChecksBeforeConversion()
    {
        Assert.That(new Asin().Evaluate(1.00000000000000000001m), Is.Null);
        Assert.That(new Acos().Evaluate(-1.00000000000000000001m), Is.Null);
        Assert.That(new Acosh().Evaluate(0.99999999999999999999m), Is.Null);
        AssertResult(new Acos().Evaluate(0.99999999999999999999m), 0.000000000141421356m);
        AssertResult(new Acosh().Evaluate(1.00000000000000000001m), 0.000000000141421356m);
        AssertResult(new Atanh().Evaluate(0.99999999999999999999m), 23.37242452022043m);
    }

    [TestCase("30 | to-radians | sin", 0.5)]
    [TestCase("0.5 | asin | to-degrees", 30)]
    [TestCase("1 | atan2(-1) | to-degrees", 135)]
    [TestCase("{y := 1, x := -1} | .y | atan2(x := .x) | to-degrees", 135)]
    [TestCase("1 | angle(-1) | to-degrees", 135)]
    [TestCase("#null | atan2(1)", null)]
    [TestCase("1 | atan2(#null)", null)]
    [TestCase("90 | to-radians | tan", null)]
    [TestCase("270 | to-radians | tan", null)]
    public void Evaluate_Pipeline(string expression, decimal? expected)
        => AssertResult((decimal?)TestExpression.CreateClosed(expression).Evaluate(null), expected);

    [Test]
    public void Atan2_EvaluatesXOncePerNonNullInput()
    {
        var calls = 0;
        var function = new Atan2(() => ++calls);
        Assert.That(function.Evaluate((decimal?)null), Is.Null);
        Assert.That(calls, Is.Zero);
        AssertResult(function.Evaluate(1m), (decimal)Math.PI / 4);
        Assert.That(calls, Is.EqualTo(1));
    }
}
