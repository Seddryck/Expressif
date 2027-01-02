using Expressif.Library.Array;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array;

[TestFixture]
public class SubstituteTest
{
    [Conformance]
    public void Substitute_Values(object? input, object? match, object? value, object? expected)
        => Assert.That(new Substitute(() => match, () => value).Evaluate(input), Is.EqualTo(expected));

    [Test]
    public void Evaluate_ComparesRecordsAndTuplesAndReusesReplacement()
    {
        static RecordValue Entry()
        {
            var record = new RecordValue();
            record.Set("key", new TupleValue("a", 1));
            return record;
        }

        var calls = 0;
        var substitute = new Substitute(() => { calls++; return Entry(); }, () => new object());
        var result = ((IEnumerable<object?>)substitute.Evaluate(new[] { Entry(), Entry() })!).ToArray();
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(result[0], Is.TypeOf<object>());
        Assert.That(result[1], Is.SameAs(result[0]));
    }

    [Test]
    public void Evaluate_ArgumentsUseEnclosingRecord()
    {
        var record = new RecordValue();
        record.Set("items", new[] { "a", "b", "a" });
        record.Set("old", "a");
        record.Set("new", "x");
        var expression = TestExpression.Create(".items | substitute(.old, .new)");
        Assert.That(expression.Evaluate(record), Is.EqualTo(new[] { "x", "b", "x" }));
    }
}
