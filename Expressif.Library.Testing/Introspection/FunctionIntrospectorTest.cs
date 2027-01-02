using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Expressif.Discovery;
using Expressif.Introspection;

namespace Expressif.Testing.Introspection;

[TestFixture]
[Category("MetadataConsistency")]
[FixtureLifeCycle(LifeCycle.SingleInstance)]
[NonParallelizable]
public class FunctionIntrospectorTest
{
    private IEnumerable<FunctionInfo> Infos { get; set; }

    [SetUp]
    public void Setup()
        => Infos ??= ExpressifIntrospection.Functions.Describe();

    [Test]
    public void Locate_ExpressifAssembly_ElementsReturned()
    {
        Debug.WriteLine($"{Infos.Count()} functions");
        Assert.That(Infos.Count(), Is.GreaterThan(1));
    }

    [Test]
    public void Locate_ExpressifAssembly_NameEqualClass()
    {
        foreach (var info in Infos)
        {
            Debug.WriteLine(info.Name);
            Assert.That(info.Name, Is.Not.Null.And.Not.Empty);
            if (info.IsIncremental)
                Assert.That(info.ImplementationType.Name, Is.EqualTo($"{info.Name.ToPascalCase()}Accumulator"));
            else
                Assert.That(info.Name.ToPascalCase(), Is.EqualTo(info.ImplementationType.Name));
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_SomeAliases()
    {
        Assert.That(Infos.Count(x => x.Aliases.Count > 0), Is.GreaterThan(1));

        foreach (var info in Infos)
        {
            Debug.WriteLine($"{info.Name}: {(info.Aliases.Any() ? info.Aliases.ElementAt(0) : string.Empty)}");
            foreach (var alias in info.Aliases)
                Assert.That(info.Aliases.ElementAt(0), Is.Not.Null.And.Not.Empty);
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_NoDuplicateAlias()
    {
        var infos = Infos.Where(x => x.Aliases.Any());
        foreach (var info in infos)
            Assert.That(infos.Count(x => x.Aliases.Contains(info.Aliases.ElementAt(0))), Is.EqualTo(1));
    }

    [Test]
    public void Locate_ExpressifAssembly_DateToAgeIsSynonymOfAge()
    {
        var info = Infos.Single(x => x.Name == "age");
        Assert.That(info.Aliases, Has.Count.EqualTo(1));
        Assert.That(info.Aliases, Does.Contain("date-to-age"));
    }

    [Test]
    public void Locate_ExpressifAssembly_DateTimeToDate()
    {
        var info = Infos.Single(x => x.Name == "datetime-to-date");
        Assert.That(info.Aliases, Has.Count.EqualTo(1));
        Assert.That(info.Aliases, Does.Contain("dateTime-to-date"));
    }

    [Test]
    public void Locate_ExpressifAssembly_TextToDateTime()
    {
        var info = Infos.Single(x => x.Name == "text-to-datetime");
        Assert.That(info.Aliases, Does.Contain("text-to-dateTime"));
    }

    [Test]
    public void Locate_ExpressifAssembly_CreationDateTime()
    {
        var info = Infos.Single(x => x.Name == "creation-datetime");
        Assert.That(info.Aliases, Has.Count.EqualTo(2));
        Assert.That(info.Aliases, Does.Contain("file-to-creation-dateTime"));
        Assert.That(info.Aliases, Does.Contain("file-to-creation-datetime"));
    }

    [Test]
    public void Locate_ExpressifAssembly_Namespace()
    {
        foreach (var info in Infos)
        {
            Debug.WriteLine($"{info.Name}: {info.Scope}");
            Assert.That(info.Scope, Is.Not.Null.And.Not.Empty);
            Assert.That(info.Scope, Does.Match("^[a-z][a-z-]*(/[a-z][a-z-]*)?$"));
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_ArithmeticFunctionsExposeNumericSubcategory()
        => Assert.That(
            Infos.Where(x => x.Scope == "numeric/arithmetic").Select(x => x.Name),
            Is.EquivalentTo(new[] { "absolute", "add", "cube-power", "cube-root", "decrement", "divide", "exp", "greatest-common-divisor", "increment", "invert", "ln", "log", "log10", "lowest-common-multiple", "multiply", "nth-root", "oppose", "percent-change", "power", "sign", "square-power", "square-root", "subtract" }));

    [TestCase("array/set", new[] { "complement", "union" })]
    [TestCase("array/aggregation", new[] { "broadcast", "scan", "sum", "reduce" })]
    [TestCase("array/combination", new[] { "zip", "zip-cycle" })]
    [TestCase("array/partitioning", new[] { "chunk", "distribute-weight" })]
    [TestCase("array/selection", new[] { "first-elements", "single" })]
    [TestCase("array/sequencing", new[] { "adjacent", "pairwise" })]
    [TestCase("numeric/rounding", new[] { "ceiling", "round" })]
    [TestCase("numeric/conversion", new[] { "null-to-zero" })]
    [TestCase("numeric/formatting", new[] { "human-readable-format-binary-bytes", "human-readable-format-decimal" })]
    [TestCase("temporal/calendar", new[] { "first-of-month", "length-of-month" })]
    [TestCase("temporal/conversion", new[] { "datetime-to-date", "null-to-date" })]
    [TestCase("text/casing", new[] { "camel-case", "lower", "upper" })]
    [TestCase("text/character", new[] { "chars", "replace-chars" })]
    [TestCase("text/concatenation", new[] { "append", "text" })]
    [TestCase("text/conversion", new[] { "code-point", "text-to-datetime" })]
    [TestCase("text/counting", new[] { "count-substring", "length" })]
    [TestCase("text/encoding", new[] { "html-to-text", "text-to-uri" })]
    [TestCase("text/filtering", new[] { "filter-chars", "retain-alpha" })]
    [TestCase("text/masking", new[] { "mask-to-text" })]
    [TestCase("text/normalization", new[] { "slug", "trim" })]
    [TestCase("text/padding", new[] { "pad-left", "pad-right" })]
    [TestCase("text/selection", new[] { "after-substring", "first-chars" })]
    [TestCase("text/tokenization", new[] { "token", "tokenize" })]
    public void Locate_ExpressifAssembly_FunctionsExposeBehavioralSubcategory(string scope, string[] names)
        => Assert.That(
            Infos.Where(x => x.Scope == scope).Select(x => x.Name),
            Is.SupersetOf(names));

    [Test]
    public void Describe_AllFunctionsExposeExpressifInputAndOutputTypes()
    {
        foreach (var info in Infos)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(info.Input, Is.Not.Null.And.Not.Empty, info.Name);
                Assert.That(info.Output, Is.Not.Null.And.Not.Empty, info.Name);
            }
        }
    }

    [Test]
    public void Describe_Apply_ExposesIntentionalDynamicContract()
    {
        var info = Infos.Single(x => x.Name == "apply");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Input, Is.EqualTo("any"));
            Assert.That(info.Output, Is.EqualTo("any"));
        }
    }

    [TestCase("round", "numeric", "numeric")]
    [TestCase("length", "text", "integer")]
    [TestCase("unix-to-datetime", "numeric", "date-time")]
    [TestCase("datetime-to-unix", "date-time | datetimeoffset", "numeric")]
    [TestCase("datetime-to-date", "date-time | datetimeoffset", "date")]
    [TestCase("next-weekday", "date-time | datetimeoffset", "date")]
    [TestCase("reverse", "array", "array")]
    [TestCase("flat-map", "array", "array")]
    [TestCase("to-tuple", "array", "tuple")]
    [TestCase("single", "array", "any")]
    [TestCase("record", "any", "record")]
    public void Describe_TypedFunction_ExposesExpressifContract(string name, string input, string output)
    {
        var info = Infos.Single(x => x.Name == name);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Converted, Is.True);
            Assert.That(info.Input, Is.EqualTo(input));
            Assert.That(info.Output, Is.EqualTo(output));
        }
    }

    [Test]
    public void Describe_UnconvertedFunctions_AreExplicitlyReported()
        => Assert.That(
            Infos.Where(x => !x.Converted).Select(x => x.Name),
            Is.EquivalentTo(new[] { "apply", "catch", "coalesce", "conditional-forward", "field", "guard", "let", "nested-field", "neutral", "recode", "switch", "throw", "try", "walk", "with" }));

    [TestCase("after-substring", "substring", "text")]
    [TestCase("first-chars", "length", "integer")]
    [TestCase("clamp", "min", "date-time | datetimeoffset")]
    [TestCase("filter", "predicate", "predicate")]
    [TestCase("window", "preceding", "integer")]
    [TestCase("window", "following", "integer")]
    [TestCase("window", "partition-by", "expression")]
    [TestCase("window", "order-by", "expression")]
    [TestCase("flat-map", "expression", "expression")]
    [TestCase("adjacent", "operation", "expression")]
    [TestCase("fold", "accumulator", "accumulator")]
    [TestCase("rolling", "accumulator", "accumulator")]
    [TestCase("rolling", "size", "integer")]
    [TestCase("next-weekday", "weekday", "weekday")]
    [TestCase("duration-between", "previous", "date | date-time | datetimeoffset | year-month")]
    [TestCase("with", "projections", "entry")]
    [TestCase("with", "body", "expression")]
    [TestCase("switch", "branches", "entry")]
    [TestCase("try", "branches", "entry")]
    [TestCase("split-while", "operation", "expression")]
    [TestCase("transform-with", "operation", "expression")]
    [TestCase("transform-with", "expressions", "expression")]
    [TestCase("transform-as", "operation", "expression")]
    [TestCase("transform-as", "expressions", "entry")]
    public void Describe_Parameter_ExposesExpressifType(string function, string parameter, string type)
        => Assert.That(
            Infos.Single(x => x.Name == function).Parameters.Single(x => x.Name == parameter).Type,
            Is.EqualTo(type));

    [Test]
    public void Describe_AllParametersExposeExpressifTypes()
        => Assert.That(
            Infos.SelectMany(x => x.Parameters).Select(x => x.Type),
            Is.All.Not.Null.And.Not.Empty);

    [TestCase("split-lengths", "lengths", "integer", true, 0)]
    [TestCase("array", "values", "any", true, 0)]
    [TestCase("record", "entries", "entry", true, 0)]
    [TestCase("coalesce", "expressions", "expression", false, 2)]
    [TestCase("switch", "branches", "entry", false, 1)]
    [TestCase("try", "branches", "entry", false, 2)]
    [TestCase("transform-with", "expressions", "expression", false, 1)]
    [TestCase("transform-as", "expressions", "entry", false, 1)]
    public void Describe_VariadicParameter_ExposesElementTypeAndVariadicity(
        string function,
        string parameter,
        string type,
        bool optional,
        int minimumCardinality)
    {
        var info = Infos.Single(x => x.Name == function).Parameters.Single(x => x.Name == parameter);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Type, Is.EqualTo(type));
            Assert.That(info.Optional, Is.EqualTo(optional));
            Assert.That(info.Variadic, Is.True);
            Assert.That(info.MinimumCardinality, Is.EqualTo(minimumCardinality));
        }
    }

    [Test]
    public void Describe_NonVariadicParameter_IsNotVariadic()
    {
        var info = Infos.Single(x => x.Name == "difference").Parameters.Single(x => x.Name == "array");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Variadic, Is.False);
            Assert.That(info.MinimumCardinality, Is.EqualTo(1));
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_ArrayFunctionsExposeAccumulatorsWrappersAndShifts()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Infos.Any(x => x.Name == "fold"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "broadcast"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "scan"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "lag"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "lead"), Is.True);

            Assert.That(Infos.Any(x => x.Name == "count"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "sum"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "min"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "max"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "first"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "last"), Is.True);
        }
    }
}
