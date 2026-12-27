using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Expressif.Discovery;
using Expressif.Introspection;

namespace Expressif.Testing.Introspection;

[TestFixture]
[FixtureLifeCycle(LifeCycle.SingleInstance)]
[NonParallelizable]
public class AccumulatorFunctionIntrospectionTest
{
    private IEnumerable<FunctionInfo> Infos { get; set; }

    [SetUp]
    public void Setup()
        => Infos ??= ExpressifIntrospection.Functions.Describe()
            .Where(info => info.IsIncremental);

    [Test]
    public void Locate_ExpressifAssembly_ElementsReturned()
    {
        Debug.WriteLine($"{Infos.Count()} accumulators");
        Assert.That(Infos.Count(), Is.EqualTo(16));
    }

    [Test]
    public void Locate_ExpressifAssembly_NameEqualClass()
    {
        foreach (var info in Infos)
        {
            Debug.WriteLine(info.Name);
            Assert.That(info.Name, Is.Not.Null.And.Not.Empty);
            Assert.That(info.ImplementationType.Name, Does.StartWith(info.Name.ToPascalCase()));
            Assert.That(info.Name.ToPascalCase(), Does.Not.Contain("accumulator"));
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_SomeAliases()
    {
        foreach (var info in Infos)
        {
            Debug.WriteLine($"{info.Name}: {(info.Aliases.Any() ? info.Aliases.ElementAt(0) : string.Empty)}");
            foreach (var alias in info.Aliases)
                Assert.That(alias, Is.Not.Null.And.Not.Empty);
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
    public void Locate_ExpressifAssembly_Namespace()
    {
        foreach (var info in Infos)
        {
            Debug.WriteLine($"{info.Name}: {info.Scope}");
            Assert.That(info.Scope, Is.EqualTo("array/aggregation"));
            Assert.That(info.Kind, Is.EqualTo("function"));
            Assert.That(info.IsIncremental, Is.True);
        }
    }

    [Test]
    public void Describe_Concat_HasNoImplodeAlias()
    {
        var info = Infos.Single(x => x.Name == "concat");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Infos.Any(x => x.Name == "implode"), Is.False);
            Assert.That(info.Aliases, Does.Not.Contain("implode"));
            Assert.That(info.DeprecatedAliases, Is.Empty);
        }
    }

    [Test]
    public void Locate_ExpressifAssembly_ArrayAccumulatorsExposed()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Infos.Any(x => x.Name == "count"), Is.True);
            Assert.That(Infos.Select(x => x.Name), Is.SupersetOf(new[] { "sum", "average", "median" }));
            Assert.That(Infos.Any(x => x.Name == "min"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "max"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "first"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "last"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "every"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "any"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "concat"), Is.True);
            Assert.That(Infos.Any(x => x.Name == "reduce"), Is.True);
        }
    }
}
