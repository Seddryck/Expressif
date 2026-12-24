using Expressif.Hosting;
using Expressif.Library.Composition;
using Expressif.Library.Units;
using Expressif.Planning;
using Expressif.Syntax;
using Expressif.Testing.Conformance;
using NUnit.Framework;

namespace Expressif.Testing.Units;

public sealed class ConvertUnitTest
{
    private static ExpressifEnvironment Environment { get; } =
        ExpressifEnvironment.Default.RegisterLibrary<UnitsLibrary>();

    [Conformance]
    public void ConvertUnit_Converts(decimal? value, string from, string to, decimal? expected)
        => Assert.That(new ConvertUnit(() => from, () => to).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void ConvertUnit_ReturnsNull(object? value, string from, string to, decimal? expected)
        => Assert.That(new ConvertUnit(() => from, () => to).Evaluate(value), Is.EqualTo(expected));

    [Test]
    [SetCulture("fr-BE")]
    public void ConvertUnit_ConvertsDecimalValuesWithInvariantCulture()
        => Assert.That(new ConvertUnit(() => "m", () => "cm").Evaluate(1.25m), Is.EqualTo(125m));

    [Test]
    public void ConvertUnit_ReturnsNullWhenTheResultOverflows()
        => Assert.That(new ConvertUnit(() => "km", () => "m").Evaluate(decimal.MaxValue), Is.Null);

    [Test]
    public void RegisteredEnvironment_BindsPositionalAndNamedArguments()
    {
        var positional = Environment.CreateClosedExpression("1000 | convert-unit(\"m\", \"km\")");
        var named = Environment.CreateClosedExpression("1000 | convert-unit(to := \"km\", from := \"m\")");

        Assert.That(positional.Evaluate(null), Is.EqualTo(1m));
        Assert.That(named.Evaluate(null), Is.EqualTo(1m));
        Assert.That(ExpressifEnvironment.Default.Catalog.Find("convert-unit"), Is.Null);
    }

    [Test]
    public void SchemaAnalysis_RequiresNumericInputAndProducesNullableNumericOutput()
    {
        var plan = LogicalPlannerFactory.Create(Environment)
            .Build(ExpressionParser.Parse("convert-unit(\"m\", \"km\")"));
        var analysis = LogicalSchemaAnalyzer.Analyze(plan);

        Assert.That(analysis.Input, Is.EqualTo(new ScalarLogicalSchema("numeric", IsNullable: true)));
        Assert.That(analysis.Output, Is.EqualTo(new ScalarLogicalSchema("numeric", IsNullable: true)));
    }
}
