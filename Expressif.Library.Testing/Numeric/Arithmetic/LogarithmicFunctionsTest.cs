using Expressif.Bindings;
using Expressif.Library.Numeric.Arithmetic;
using Expressif.Testing.Conformance;
using Expressif.Values.Casters;

namespace Expressif.Testing.Numeric.Arithmetic;

[TestFixture]
public class LogarithmicFunctionsTest
{
    private const decimal Tolerance = 0.000000000001m;

    [Conformance]
    public void Ln_Evaluate(object value, decimal? expected)
        => AssertResult(new Ln().Evaluate(value), expected);

    [Conformance]
    public void Log10_Evaluate(object value, decimal? expected)
        => AssertResult(new Log10().Evaluate(value), expected);

    [Conformance]
    public void Exp_Evaluate(object value, decimal? expected)
        => AssertResult(new Exp().Evaluate(value), expected);

    [Conformance]
    public void Log_Evaluate(object value, object basis, decimal? expected)
        => AssertResult(new Log(() => new NumericCaster().TryCast(basis, out var number) ? number : null).Evaluate(value), expected);

    private static void AssertResult(object? actual, decimal? expected)
    {
        if (expected is null or 0)
            Assert.That(actual, Is.EqualTo(expected));
        else
            Assert.That(actual, Is.EqualTo(expected).Within(Tolerance));
    }

    [TestCase(0.001)]
    [TestCase(0.5)]
    [TestCase(1)]
    [TestCase(8)]
    [TestCase(1000000)]
    public void LnThenExp_RoundTripsWithinRelativeTolerance(decimal value)
        => Assert.That(new Exp().Evaluate(new Ln().Evaluate(value)), Is.EqualTo(value).Within(value * Tolerance));

    [Test]
    public void Log10_NestedCallsPreserveLiterals()
        => Assert.That(TestExpression.CreateClosed("T(\"log10\", 100 | log10, 10 | log10()) | tuple-first").Evaluate(null), Is.EqualTo("log10"));

    [Test]
    public void Log10_PreservesFieldName()
        => Assert.That(TestExpression.Create(".log10 | log10").Evaluate(new { log10 = 100 }), Is.EqualTo(2));

    [Test]
    public void Log10_ChainedCalls()
        => Assert.That(TestExpression.CreateClosed("10000000000 | log10 | log10").Evaluate(null), Is.EqualTo(1));

    [Test]
    public void Log_NamedBaseReadsEnclosingRecord()
        => Assert.That(TestExpression.Create(".value | log(base := .radix)").Evaluate(new { value = 8, radix = 2 }), Is.EqualTo(3));

    [Test]
    public void Log_MissingBaseFailsBinding()
        => Assert.That(() => TestExpression.CreateClosed("8 | log"), Throws.InstanceOf<BindingException>());

    [TestCase("8 | log(#null)")]
    [TestCase("#null | log(2)")]
    [TestCase("#null | ln")]
    [TestCase("#null | log10")]
    [TestCase("#null | exp")]
    public void Evaluate_NullPropagates(string expression)
        => Assert.That(TestExpression.CreateClosed(expression).Evaluate(null), Is.Null);

    [Test]
    public void Log_ReadsBaseOnceOnlyForPositiveInput()
    {
        var calls = 0;
        var log = new Log(() =>
        {
            calls++;
            return 2;
        });
        log.Evaluate((decimal?)null);
        log.Evaluate(0m);
        log.Evaluate(-1m);
        Assert.That(calls, Is.Zero);
        Assert.That(log.Evaluate(8m), Is.EqualTo(3));
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public void Log_PreservesDecimalDistanceFromOne()
    {
        const decimal basis = 1.0000000000000000000000000001m;
        Assert.That(new Log(() => basis).Evaluate(basis), Is.EqualTo(1));
        Assert.That(new Log(() => basis).Evaluate(decimal.MaxValue), Is.Null);
    }

    [Test]
    public void Exp_RoundsToSmallestDecimalBeforeUnderflow()
        => Assert.That(new Exp().Evaluate(-65m), Is.EqualTo(0.0000000000000000000000000001m));
}
