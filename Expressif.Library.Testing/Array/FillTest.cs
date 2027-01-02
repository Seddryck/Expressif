using Expressif.Library.Array;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array;

[TestFixture]
public class FillTest
{
    [Conformance]
    public void Fill_Whole(object? input, object? value, object? expected)
        => Assert.That(new Fill(() => value).Evaluate(input), Is.EqualTo(expected));

    [Conformance]
    public void Fill_From(object? input, object? value, int start, object? expected)
        => Assert.That(new Fill(() => value, () => start).Evaluate(input), Is.EqualTo(expected));

    [Conformance]
    public void Fill_Range(object? input, object? value, int start, int length, object? expected)
        => Assert.That(new Fill(() => value, () => start, () => length).Evaluate(input), Is.EqualTo(expected));

    [Test]
    public void Evaluate_EvaluatesArgumentsOnceAndCopiesInput()
    {
        object[] source = [1, 2, 3];
        var calls = new List<string>();
        var fill = new Fill(
            () => { calls.Add("value"); return new object(); },
            () => { calls.Add("start"); return 1; },
            () => { calls.Add("length"); return 2; });
        var result = ((IEnumerable<object?>)fill.Evaluate(source)!).ToArray();
        Assert.That(calls, Is.EqualTo(new[] { "value", "start", "length" }));
        Assert.That(result[1], Is.SameAs(result[2]));
        Assert.That(source, Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Evaluate_NamedArgumentsUseEnclosingRecord()
    {
        var record = new RecordValue();
        record.Set("items", new[] { 1, 2, 3 });
        record.Set("replacement", 9);
        record.Set("offset", 1);
        record.Set("size", 1);
        var expression = TestExpression.Create(".items | fill(length := .size, value := .replacement, start := .offset)");
        Assert.That(expression.Evaluate(record), Is.EqualTo(new[] { 1, 9, 3 }));
    }
}
