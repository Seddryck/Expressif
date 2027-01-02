using System.Collections;
using Expressif.Functions;
using Expressif.Library.Array.Selection;
using Expressif.Predicates;
using Expressif.Testing.Conformance;
using Expressif.Values;
using Moq;

namespace Expressif.Testing.Array.Selection;

[TestFixture]
public class MatchSelectionTest
{
    [Conformance]
    public void FirstMatch_Selection(object? input, string predicate, object? expected)
        => Assert.That(new FirstMatch(() => TestPredication.Create(predicate)).Evaluate(input), Is.EqualTo(expected));

    [Conformance]
    public void LastMatch_Selection(object? input, string predicate, object? expected)
        => Assert.That(new LastMatch(() => TestPredication.Create(predicate)).Evaluate(input), Is.EqualTo(expected));

    [Conformance]
    public void SingleMatch_Selection(object? input, string predicate, object? expected)
        => Assert.That(new SingleMatch(() => TestPredication.Create(predicate)).Evaluate(input), Is.EqualTo(expected));

    [TestCase("first-match")]
    [TestCase("last-match")]
    [TestCase("single-match")]
    public void Evaluate_RecordPredicateReturnsOriginalElement(string name)
    {
        var record = new RecordValue();
        record.Set("key", "research_power");
        var expression = TestExpression.Create($"{name}(.key | equivalent-to(\"research_power\"))");
        Assert.That(expression.Evaluate(new[] { record }), Is.SameAs(record));
    }

    [TestCase(null)]
    [TestCase("match")]
    public void FirstMatch_StopsAndDisposesAtMatch(string? match)
    {
        var disposed = false;
        IEnumerable<object?> Source()
        {
            try
            {
                yield return "skip";
                yield return match;
                throw new InvalidOperationException("Read past match.");
            }
            finally
            {
                disposed = true;
            }
        }

        var visited = new List<object?>();
        var predicate = new Mock<IPredicate>();
        predicate.Setup(p => p.Evaluate(It.IsAny<object?>())).Returns((object? item) =>
        {
            visited.Add(item);
            return Equals(item, match);
        });

        Assert.That(new FirstMatch(() => predicate.Object).Evaluate(Source()), Is.SameAs(match));
        Assert.That(visited, Is.EqualTo(new[] { "skip", match }));
        Assert.That(disposed, Is.True);
    }

    [Test]
    public void FirstMatch_PredicateFailsBeforeMatch_PropagatesException()
    {
        var predicate = new Mock<IPredicate>();
        predicate.Setup(p => p.Evaluate(It.IsAny<object?>())).Throws<InvalidOperationException>();
        Assert.Throws<InvalidOperationException>(() => new FirstMatch(() => predicate.Object).Evaluate(new[] { 1 }));
    }

    [TestCase("last-match")]
    [TestCase("single-match")]
    public void Evaluate_NullCountsAsAMatchAndEveryElementIsVisited(string name)
    {
        var visited = new List<object?>();
        var predicate = new Mock<IPredicate>();
        predicate.Setup(p => p.Evaluate(It.IsAny<object?>())).Returns((object? item) =>
        {
            visited.Add(item);
            return true;
        });
        object?[] items = name == "last-match" ? [1, null] : [null, 1];
        IFunction<IEnumerable, object?> function = name switch
        {
            "last-match" => new LastMatch(() => predicate.Object),
            _ => new SingleMatch(() => predicate.Object),
        };

        Assert.That(function.Evaluate(items), Is.Null);
        Assert.That(visited, Is.EqualTo(items));
    }
}
