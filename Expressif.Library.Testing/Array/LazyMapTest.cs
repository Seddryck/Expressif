using System.Data;
using Expressif.Hosting;
using Expressif.Values;
using Moq;

namespace Expressif.Testing.Array;

public class LazyMapTest
{
    [Test]
    public void Evaluate_ArrayLiteral_DefersBothMapsUntilEnumeration()
    {
        var expression = ExpressifEnvironment.Default.CreateClosedExpression(
            "{1, 2, 3} | map(add(1)) | map(multiply(2))");
        var result = expression.Evaluate(null);

        Assert.That(result, Is.Not.InstanceOf<System.Array>());
        Assert.That(((IEnumerable<object?>)result!).ToArray(), Is.EqualTo(new[] { 4m, 6m, 8m }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Evaluate_Collection_ObservesChangesUntilConsumerTakesSnapshot(bool list)
    {
        IList<int> source = list ? new List<int> { 1, 2 } : new[] { 1, 2 };
        var expression = ExpressifEnvironment.Default.CreateExpression("map(add(1)) | map(multiply(2))");
        var result = (IEnumerable<object?>)expression.Evaluate(source)!;

        source[0] = 4;
        var snapshot = result.ToArray();
        source[0] = 7;

        Assert.That(snapshot, Is.EqualTo(new[] { 10m, 6m }));
    }

    [Test]
    public void Evaluate_StopsEarly_DoesNotReadAheadAndDisposesEnumerator()
    {
        var reads = 0;
        var disposed = false;
        IEnumerable<int> Source()
        {
            try
            {
                reads++;
                yield return 10;
                reads++;
                yield return 20;
            }
            finally
            {
                disposed = true;
            }
        }

        var expression = ExpressifEnvironment.Default.CreateExpression("map(add(1))");
        var result = (IEnumerable<object?>)expression.Evaluate(Source())!;
        Assert.That(reads, Is.Zero);
        Assert.That(result.Take(1).ToArray(), Is.EqualTo(new[] { 11m }));
        Assert.That(reads, Is.EqualTo(1));
        Assert.That(disposed, Is.True);
    }

    [Test]
    public void Evaluate_Slice_StopsAtExclusiveEnd()
    {
        var expression = ExpressifEnvironment.Default.CreateExpression("map(add(1)) | slice(1, 2)");

        var result = expression.Evaluate(new[] { 0m, 1m, decimal.MaxValue });

        Assert.That(result, Is.EqualTo(new[] { 2m }));
    }

    [Test]
    public void Evaluate_Zip_StopsWhenRightArrayEnds()
    {
        var expression = ExpressifEnvironment.Default.CreateExpression("map(add(1)) | zip({\"a\"})");

        var result = expression.Evaluate(new[] { 1m, decimal.MaxValue });

        Assert.That(result, Is.EqualTo(new[] { new TupleValue(2m, "a") }));
    }

    [Test]
    public void Evaluate_LaterTransformationFails_ThrowsOnlyWhenRequested()
    {
        var expression = ExpressifEnvironment.Default.CreateExpression("map(add(1))");
        var result = (IEnumerable<object?>)expression.Evaluate(new[] { 1m, decimal.MaxValue })!;
        using var iterator = result.GetEnumerator();

        Assert.That(iterator.MoveNext(), Is.True);
        Assert.That(iterator.Current, Is.EqualTo(2m));
        Assert.Throws<OverflowException>(() => iterator.MoveNext());
    }

    [Test]
    public void Evaluate_NestedMaps_RetainEachEvaluationsContext()
    {
        var calls = 0;
        var context = EvaluationContext.CreateBuilder().AddProvider("offset", _ => ++calls).Build();
        var expression = ExpressifEnvironment.Default.CreateExpression("map(map(add(@offset)))").WithContext(context);
        var source = new[] { new[] { 5 } };
        var first = (IEnumerable<object?>)expression.Evaluate(source)!;
        var second = (IEnumerable<object?>)expression.Evaluate(source)!;

        Assert.That(second.Single(), Is.EqualTo(new[] { 7m }));
        Assert.That(first.Single(), Is.EqualTo(new[] { 6m }));
        Assert.That(calls, Is.EqualTo(2));
    }

    [Test]
    public void Evaluate_DataReader_ReadsOnlyRequestedRowsAndPreservesPreviousFields()
    {
        using var table = new DataTable();
        table.Columns.Add("name", typeof(string));
        table.Columns.Add("amount", typeof(int));
        table.Rows.Add("A", 12);
        table.Rows.Add("B", DBNull.Value);
        table.Rows.Add("C", 42);
        using var rows = table.CreateDataReader();
        var reader = new Mock<IDataReader>(MockBehavior.Strict);
        reader.SetupGet(r => r.FieldCount).Returns(() => rows.FieldCount);
        reader.Setup(r => r.GetName(It.IsAny<int>())).Returns((int index) => rows.GetName(index));
        reader.Setup(r => r.GetValue(It.IsAny<int>())).Returns((int index) => rows.GetValue(index));
        reader.Setup(r => r.Read()).Returns(rows.Read);
        var expression = ExpressifEnvironment.Default.CreateExpression("map(record(label := .name, value := .amount))");

        var result = (IEnumerable<object?>)expression.Evaluate(reader.Object)!;
        reader.Verify(r => r.Read(), Times.Never);
        using var iterator = result.Cast<RecordValue>().GetEnumerator();
        Assert.That(iterator.MoveNext(), Is.True);
        var first = iterator.Current;
        reader.Verify(r => r.Read(), Times.Once);
        Assert.That(iterator.MoveNext(), Is.True);
        reader.Verify(r => r.Read(), Times.Exactly(2));
        Assert.That(iterator.Current["label"], Is.EqualTo("B"));
        Assert.That(iterator.Current["value"], Is.Null);
        Assert.That(first["label"], Is.EqualTo("A"));
        Assert.That(first["value"], Is.EqualTo(12));
    }

    [Test]
    public void Evaluate_EnumerableReader_ExposesIndependentRecordsAndLeavesReaderOpen()
    {
        using var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Rows.Add(1);
        table.Rows.Add(2);
        using var reader = table.CreateDataReader();
        var expression = ExpressifEnvironment.Default.CreateExpression("map(identity)");

        var records = ((IEnumerable<object?>)expression.Evaluate(reader)!).Cast<RecordValue>().ToArray();

        Assert.That(records.Select(row => row["id"]), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(reader.IsClosed, Is.False);
    }
}
