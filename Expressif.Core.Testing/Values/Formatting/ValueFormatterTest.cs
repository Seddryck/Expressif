using System;
using Expressif.Values;

namespace Expressif.Testing.Values.Formatting;

public class ValueFormatterTest
{
    [Test]
    public void Format_OrderingValues_UsesCanonicalLiterals()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ValueFormatter.Format(OrderingValue.Less), Is.EqualTo("#less"));
            Assert.That(ValueFormatter.Format(OrderingValue.Equal), Is.EqualTo("#equal"));
            Assert.That(ValueFormatter.Format(OrderingValue.Greater), Is.EqualTo("#greater"));
        });
    }

    [Test]
    public void Format_DateTimeOffset_PreservesOffsetAndFractionalSeconds()
    {
        var value = new DateTimeOffset(2026, 8, 17, 14, 30, 0, TimeSpan.FromMinutes(-210)).AddTicks(1234567);
        Assert.That(ValueFormatter.Format(value), Is.EqualTo("#\"2026-08-17T14:30:00.1234567-03:30\""));
    }

    [Test]
    public void Format_Record_QuotesStringsWithoutTypeAmbiguity()
    {
        var record = new RecordValue();
        record.Set("name", "Alice");
        record.Set("country", "United Kingdom");
        record.Set("booleanText", "true");

        var result = ValueFormatter.Format(record);

        Assert.That(result, Is.EqualTo("{name := \"Alice\", country := \"United Kingdom\", booleanText := \"true\"}"));
    }

    [Test]
    public void Format_Record_PreservesOrderAndNestedValues()
    {
        var nested = new RecordValue();
        nested.Set("city", "Brussels");
        nested.Set("country", "Belgium");

        var record = new RecordValue();
        record.Set("name", "Alice");
        record.Set("address", nested);
        record.Set("roles", new object?[] { "admin", "reviewer" });

        var result = ValueFormatter.Format(record);

        Assert.That(result, Is.EqualTo("{name := \"Alice\", address := {city := \"Brussels\", country := \"Belgium\"}, roles := {\"admin\", \"reviewer\"}}"));
    }

    [Test]
    public void Format_Record_UsesBareGeneratedFieldName()
    {
        var record = new RecordValue();
        record.Set("__NONAME_0", "Alice");
        record.Set("active", true);

        var result = ValueFormatter.Format(record);

        Assert.That(result, Is.EqualTo("{__NONAME_0 := \"Alice\", active := #true}"));
    }

    [Test]
    public void Format_Array_PreservesScalarSyntax()
    {
        object?[] array = [true, "Ada", 10.5m, new DateOnly(2026, 8, 28), new DateTime(2026, 8, 28, 14, 30, 45)];

        Assert.That(
            ValueFormatter.Format(array),
            Is.EqualTo("{#true, \"Ada\", 10.5, #\"2026-08-28\", #\"2026-08-28T14:30:45\"}"));
    }

    [Test]
    public void Format_Tuple_PreservesScalarSyntax()
    {
        var tuple = new TupleValue(true, "Ada", 10.5m, new DateOnly(2026, 8, 28), new DateTime(2026, 8, 28, 14, 30, 45));

        Assert.That(
            ValueFormatter.Format(tuple),
            Is.EqualTo("T(#true, \"Ada\", 10.5, #\"2026-08-28\", #\"2026-08-28T14:30:45\")"));
    }

    [Test]
    public void Format_Record_PreservesScalarSyntax()
    {
        var record = new RecordValue();
        record.Set("boolean", true);
        record.Set("string", "Ada");
        record.Set("numeric", 10.5m);
        record.Set("date", new DateOnly(2026, 8, 28));
        record.Set("datetime", new DateTime(2026, 8, 28, 14, 30, 45));

        Assert.That(
            ValueFormatter.Format(record),
            Is.EqualTo("{boolean := #true, string := \"Ada\", numeric := 10.5, date := #\"2026-08-28\", datetime := #\"2026-08-28T14:30:45\"}"));
    }

    [Test]
    public void Format_BuiltInQuotedLiterals_CanIncludeTypeSuffixes()
    {
        var values = new object[]
        {
            new DateOnly(2026, 8, 28),
            new DateTime(2026, 8, 28, 14, 30, 45),
            new TimeOnly(14, 30, 45),
        };
        var options = new ValueFormattingOptions { IncludeBuiltInQuotedLiteralTypeSuffixes = true };

        Assert.That(
            ValueFormatter.Format(values, options),
            Is.EqualTo("{#\"2026-08-28\":date, #\"2026-08-28T14:30:45\":datetime, #\"14:30:45\":time}"));
    }

    [Test]
    public void Format_DbNull_ReturnsNullLiteral()
        => Assert.That(ValueFormatter.Format(DBNull.Value), Is.EqualTo("null"));

    [Test]
    public void Format_Pretty_IndentsNestedStructuredValues()
    {
        var record = new RecordValue();
        record.Set("name", "Alice");
        record.Set("roles", new object?[] { "admin", new TupleValue(true, 10.5m) });

        var result = ValueFormatter.Format(record, ValueFormat.Pretty);

        Assert.That(result, Is.EqualTo(
            "{\n  name := \"Alice\",\n  roles := {\n    \"admin\",\n" +
            "    T(\n      #true,\n      10.5\n    )\n  }\n}"));
    }

    [Test]
    public void Format_Pretty_FormatsPairsDictionariesAndGroupings()
    {
        var pair = new PairValue("BE", new object?[] { "Alice", "Bob" });
        var dictionary = new DictionaryValue([pair]);
        var grouping = new GroupingValue([pair]);

        Assert.Multiple(() =>
        {
            Assert.That(ValueFormatter.Format(pair, ValueFormat.Pretty), Is.EqualTo(
                "(\n  \"BE\" =>\n  {\n    \"Alice\",\n    \"Bob\"\n  }\n)"));
            Assert.That(ValueFormatter.Format(dictionary, ValueFormat.Pretty), Is.EqualTo(
                "!{\n  (\n    \"BE\" =>\n    {\n      \"Alice\",\n      \"Bob\"\n    }\n  )\n}"));
            Assert.That(ValueFormatter.Format(grouping, ValueFormat.Pretty), Is.EqualTo(
                "#{\n  (\n    \"BE\" =>\n    {\n      \"Alice\",\n      \"Bob\"\n    }\n  )\n}"));
        });
    }

    [Test]
    public void Format_Pretty_KeepsEmptyStructuredValuesOnOneLine()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ValueFormatter.Format(Array.Empty<object?>(), ValueFormat.Pretty), Is.EqualTo("{}"));
            Assert.That(ValueFormatter.Format(new TupleValue(), ValueFormat.Pretty), Is.EqualTo("T()"));
            Assert.That(ValueFormatter.Format(new RecordValue(), ValueFormat.Pretty), Is.EqualTo("{}"));
            Assert.That(ValueFormatter.Format(new DictionaryValue([]), ValueFormat.Pretty), Is.EqualTo("!{}"));
            Assert.That(ValueFormatter.Format(new GroupingValue([]), ValueFormat.Pretty), Is.EqualTo("#{}"));
        });
    }

    [Test]
    public void Format_InvalidValueFormat_Throws()
        => Assert.That(
            () => ValueFormatter.Format(42, (ValueFormat)99),
            Throws.TypeOf<ArgumentOutOfRangeException>());

    [TestCase("", "{\n1,\n2\n}")]
    [TestCase(" ", "{\n 1,\n 2\n}")]
    [TestCase("\t", "{\n\t1,\n\t2\n}")]
    public void Format_Pretty_UsesCustomIndentation(string indentation, string expected)
        => Assert.That(
            ValueFormatter.Format(new object?[] { 1, 2 }, ValueFormat.Pretty, indentation),
            Is.EqualTo(expected));

    [Test]
    public void Format_IndentationContainingLineBreak_Throws()
        => Assert.That(
            () => ValueFormatter.Format(42, ValueFormat.Pretty, "\n"),
            Throws.ArgumentException);

    [TestCase(7, "T(1, 2)")]
    [TestCase(6, "T(\n  1,\n  2\n)")]
    public void Format_PrettyInlineTuple_UsesInclusivePreferredWidth(int width, string expected)
        => Assert.That(
            ValueFormatter.Format(new TupleValue(1, 2), PrettyWithInlineTuples(width)),
            Is.EqualTo(expected));

    [Test]
    public void Format_PrettyInlineTuple_CountsCurrentColumn()
    {
        var value = new object?[] { new TupleValue(1, 2) };

        Assert.Multiple(() =>
        {
            Assert.That(ValueFormatter.Format(value, PrettyWithInlineTuples(9)),
                Is.EqualTo("{\n  T(1, 2)\n}"));
            Assert.That(ValueFormatter.Format(value, PrettyWithInlineTuples(8)),
                Is.EqualTo("{\n  T(\n    1,\n    2\n  )\n}"));
        });
    }

    [Test]
    public void Format_PrettyInlineTuple_TreatsFittingStructuredSubtreeAsAtomic()
    {
        var value = new TupleValue(1, new object?[] { 2, 3 });

        Assert.That(
            ValueFormatter.Format(value, PrettyWithInlineTuples(14)),
            Is.EqualTo("T(1, {2, 3})"));
    }

    [Test]
    public void Format_PrettyInlineTuple_FormatsEligibleDescendantsWhenParentDoesNotFit()
    {
        var value = new TupleValue(new object?[] { 12345 }, new TupleValue(2, 3));

        Assert.That(
            ValueFormatter.Format(value, PrettyWithInlineTuples(12)),
            Is.EqualTo("T(\n  {\n    12345\n  },\n  T(2, 3)\n)"));
    }

    [Test]
    public void Format_PrettyInlineTuple_DoesNotInlineUnselectedStructuredTypes()
        => Assert.That(
            ValueFormatter.Format(new object?[] { 1, 2 }, PrettyWithInlineTuples(80)),
            Is.EqualTo("{\n  1,\n  2\n}"));

    [Test]
    public void Format_Compact_IgnoresInlinePolicy()
    {
        var options = new ValueFormattingOptions
        {
            InlineValueTypes = new HashSet<Type> { typeof(TupleValue) },
            PreferredLineWidth = 1,
        };

        Assert.That(ValueFormatter.Format(new TupleValue(1, 2), options), Is.EqualTo("T(1, 2)"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Format_NonPositivePreferredWidth_Throws(int width)
        => Assert.That(
            () => ValueFormatter.Format(42, new ValueFormattingOptions { PreferredLineWidth = width }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

    private static ValueFormattingOptions PrettyWithInlineTuples(int width)
        => new()
        {
            Format = ValueFormat.Pretty,
            InlineValueTypes = new HashSet<Type> { typeof(TupleValue) },
            PreferredLineWidth = width,
        };
}
