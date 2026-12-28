using Expressif.Library.Array;
using Expressif.Testing.Conformance;
using Expressif.Values;

namespace Expressif.Testing.Array;

[TestFixture]
public class CompactTest
{
    [Conformance]
    public void Compact_Values(object? input, object? expected)
        => Assert.That(new Compact().Evaluate(input), Is.EqualTo(expected));

    [Test]
    public void Evaluate_UsesNullPredicateAndPreservesStructuredValues()
    {
        var record = new RecordValue();
        record.Set("field", null);
        var tuple = new TupleValue(null, 1);
        object?[] source = [false, 0, "", null, DBNull.Value, "(null)", record, tuple];
        Assert.That(new Compact().Evaluate(source), Is.EqualTo(new object[] { false, 0, "", record, tuple }));
    }
}
