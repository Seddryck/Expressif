using Expressif.Library.Array.Selection;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array.Selection;

[TestFixture]
public class AssocTest
{
    [Conformance]
    public void Assoc_Lookup(object? input, object? key, object? expected)
        => Assert.That(new Assoc(() => key).Evaluate(input), Is.EqualTo(expected));

    [Test]
    public void Evaluate_StopsAtFirstMatchingArrayAndReturnsItIntact()
    {
        var entry = new object[] { "a", 1, 2 };
        IEnumerable<object> Entries()
        {
            yield return new TupleValue("a", 0);
            yield return new RecordValue();
            yield return entry;
            throw new InvalidOperationException();
        }

        var calls = 0;
        var result = new Assoc(() => ++calls == 1 ? "a" : null).Evaluate(Entries());
        Assert.That(result, Is.SameAs(entry));
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public void Evaluate_ReadsOnlyTheKeyAndDisposesTheEntryEnumerator()
    {
        var disposed = false;
        IEnumerable<object?> Entry()
        {
            try
            {
                yield return null;
                throw new InvalidOperationException("The value must not be read.");
            }
            finally
            {
                disposed = true;
            }
        }

        var entry = Entry();
        var result = new Assoc(() => null).Evaluate(new object[] { System.Array.Empty<object>(), entry });
        Assert.That(result, Is.SameAs(entry));
        Assert.That(disposed, Is.True);
    }

    [Test]
    public void Evaluate_KeyUsesEnclosingRecord()
    {
        var record = new RecordValue();
        record.Set("rows", new object[][] { ["a", 1], ["b", 2] });
        record.Set("id", "b");
        var expression = TestExpression.Create(".rows | assoc(.id)");
        Assert.That(expression.Evaluate(record), Is.EqualTo(new object[] { "b", 2 }));
    }
}
