using System.Collections;
using Expressif.Bindings;
using Expressif.Functions;
using Expressif.Library.Array.Aggregation;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array.Aggregation;

public class RollingTest
{
    [Conformance]
    public void Rolling_Frames(object? input, string source, int size, string accumulator, string expected)
    {
        var rolling = TestExpression.Create($"{source} | rolling({size}, {accumulator})");
        var reference = TestExpression.Create($"{source} | window(preceding := {size - 1}, following := 0) | map($1 | fold({accumulator}))");
        var result = rolling.Evaluate(input);
        Assert.That(ValueFormatter.Format(result), Is.EqualTo(expected));
        Assert.That(result, Is.EqualTo(reference.Evaluate(input)));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("1.5")]
    public void Evaluate_InvalidSize_RequiresPositiveInteger(string size)
        => Assert.That(() => TestExpression.Create($"{{1, 2}} | rolling({size}, sum)").Evaluate(null),
            Throws.TypeOf<StructuralValidationException>().With.Message.Contains("positive integer"));

    [TestCase("{1, 2}", "lower")]
    [TestCase("{}", "lower")]
    public void Bind_NonAccumulator_RejectsEvenForEmptyInput(string source, string argument)
        => Assert.That(() => TestExpression.Create($"{source} | rolling(2, {argument})"),
            Throws.TypeOf<NotImplementedFunctionException>());

    [TestCase("42")]
    [TestCase("\"lower\"")]
    public void Bind_InvalidLiteral_RequiresAccumulator(string argument)
        => Assert.That(() => TestExpression.Create($"{{}} | rolling(2, {argument})"),
            Throws.TypeOf<BindingException>().With.Message.Contains("accumulator"));

    [Test]
    public void Evaluate_QuotedAccumulator_MatchesFold()
    {
        var expression = TestExpression.Create("{1, 2, 3} | rolling(2, \"sum\")");
        Assert.That(expression.Evaluate(null), Is.EqualTo(new[] { 1m, 3m, 5m }));
    }

    [Test]
    public void Evaluate_NamedArguments_ReadSizeFromEnclosingRecord()
    {
        var expression = TestExpression.CreateClosed("{width := 2, values := {1, 2, 3}} | .values | rolling(accumulator := sum, size := ^.width)");
        Assert.That(expression.Evaluate(null), Is.EqualTo(new[] { 1m, 3m, 5m }));
    }

    [Test]
    public void Evaluate_ReusableCall_ReadsSizeOncePerEvaluation()
    {
        var calls = 0;
        IFunction<IEnumerable, IEnumerable?> rolling = new Rolling(() => ++calls, () => new SumAccumulator());
        Assert.That(rolling.Evaluate(new[] { 1, 2, 3 }), Is.EqualTo(new[] { 1m, 2m, 3m }));
        Assert.That(rolling.Evaluate(new[] { 1, 2, 3 }), Is.EqualTo(new[] { 1m, 3m, 5m }));
        Assert.That(calls, Is.EqualTo(2));
    }
}
