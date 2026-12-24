using Expressif.Functions;
using Expressif.Library.Special;
using Expressif.Testing.Conformance;
using Expressif.Values.Casters;
using Expressif.Values;
using System.Numerics;
using Expressif.Bindings;

namespace Expressif.Testing.Special;

[TestFixture]
public class CoerceFunctionsTest
{
    [Conformance]
    public void CoerceDatetimeoffset_Valid(string input, DateTimeOffset? expected)
    {
        var result = new CoerceDateTimeOffset().Evaluate(input);
        Assert.That(result.HasValue, Is.EqualTo(expected.HasValue));
        if (result.HasValue && expected.HasValue)
            Assert.That(result.Value.EqualsExact(expected.Value), Is.True);
    }

    [Test]
    public void OffsetConversions_PreserveTheRequestedComponents()
    {
        var input = new DateTimeOffset(2026, 7, 15, 0, 30, 0, TimeSpan.FromHours(2)).AddTicks(1234567);
        Assert.Multiple(() =>
        {
            Assert.That(TestExpression.Create("coerce(:date)").Evaluate(input), Is.EqualTo(new DateOnly(2026, 7, 15)));
            Assert.That(TestExpression.Create("coerce(:time)").Evaluate(input), Is.EqualTo(TimeOnly.FromDateTime(input.DateTime)));
            Assert.That(TestExpression.Create("coerce(:datetime)").Evaluate(input), Is.EqualTo(input.DateTime));
            Assert.That(TestExpression.Create("coerce-datetime").Evaluate(input), Is.EqualTo(input.DateTime));
            Assert.That(TestExpression.Create("datetimeoffset-to-utc-datetime").Evaluate(input), Is.EqualTo(input.UtcDateTime));
            Assert.That(TestExpression.Create("coerce-text").Evaluate(input), Is.EqualTo("2026-07-15T00:30:00.1234567+02:00"));
            Assert.That(((DateTimeOffset)TestExpression.Create("coerce-text | coerce(:datetimeoffset)").Evaluate(input)!).EqualsExact(input), Is.True);
            Assert.That(TestExpression.Create("coerce(:datetimeoffset)").Evaluate(input.DateTime), Is.Null);
            Assert.That(TestExpression.Create("coerce-datetimeoffset").Evaluate("2026-07-15T00:30:00"), Is.Null);
        });
    }

    [Test]
    public void OffsetConversions_ExposeTypedContractsAndCasterSemantics()
    {
        var value = new DateTimeOffset(2026, 7, 15, 0, 30, 0, TimeSpan.FromHours(2)).AddTicks(1234567);
        var text = "2026-07-15T00:30:00.1234567+02:00";
        IFunction<DateTimeOffset, DateTimeOffset?> identity = new CoerceDateTimeOffset();
        IFunction<string, DateTimeOffset?> parse = new CoerceDateTimeOffset();
        IFunction<DateTimeOffset, DateTime?> datetime = new CoerceDateTime();
        IFunction<DateTimeOffset, DateOnly?> date = new CoerceDate();
        IFunction<DateTimeOffset, TimeOnly?> time = new CoerceTime();
        IFunction<DateTimeOffset, string?> format = new CoerceText();
        var caster = new DateTimeOffsetCaster();
        Assert.Multiple(() =>
        {
            Assert.That(identity.Evaluate(value)!.Value.EqualsExact(value), Is.True);
            Assert.That(parse.Evaluate(text)!.Value.EqualsExact(value), Is.True);
            Assert.That(datetime.Evaluate(value), Is.EqualTo(value.DateTime));
            Assert.That(date.Evaluate(value), Is.EqualTo(DateOnly.FromDateTime(value.DateTime)));
            Assert.That(time.Evaluate(value), Is.EqualTo(TimeOnly.FromDateTime(value.DateTime)));
            Assert.That(format.Evaluate(value), Is.EqualTo(text));
            Assert.That(caster.Cast(value).EqualsExact(value), Is.True);
            Assert.That(caster.Cast(text).EqualsExact(value), Is.True);
            Assert.That(caster.Parse(text).EqualsExact(value), Is.True);
            Assert.That(caster.TryCast(value.DateTime, out _), Is.False);
            Assert.That(() => caster.Cast(value.DateTime), Throws.TypeOf<InvalidCastException>());
            Assert.That(() => caster.Parse("invalid"), Throws.TypeOf<FormatException>());
            Assert.That(new Caster().Cast<DateTimeOffset>(text).EqualsExact(value), Is.True);
        });
    }

    [Conformance]
    public void Coerce_Valid_TypeDirected(object? value, string expression, string expected)
    {
        var input = value is string text
            ? text is "#less" or "#equal" or "#greater"
                ? TestExpression.CreateClosed(text).Evaluate(null)
                : text.Contains("=>")
                ? TestExpression.CreateClosed(text).Evaluate(null)
                : text.StartsWith("T(") || text.StartsWith('{')
                    ? new ParameterValueConverter().Parse(text)
                    : value
            : value;
        Assert.That(ValueFormatter.Format(TestExpression.Create(expression).Evaluate(input)), Is.EqualTo(expected));
    }

    [TestCase("coerce()")]
    [TestCase("coerce(:text, $2 -> :integer)")]
    [TestCase("coerce(name -> :text, $2 -> :integer)")]
    [TestCase("coerce(age -> :integer, age -> :text)")]
    [TestCase("coerce($1 -> :integer, $1 -> :text)")]
    [TestCase("coerce($^1 -> :integer)")]
    [TestCase("coerce(:expression)")]
    public void Coerce_InvalidSpecification_ThrowsBindingError(string expression)
        => Assert.That(() => TestExpression.Create(expression), Throws.Exception);

    [Test]
    public void Coerce_Constructors_SeparatePositionalTypesFromSelectorMappings()
    {
        var positional = new Coerce(typeof(int));
        var record = new RecordValue();
        record.Set("age", "42");
        var selective = new Coerce(new CoercionMapping(
            new FieldCoercionSelector("age"),
            typeof(int)));

        Assert.Multiple(() =>
        {
            Assert.That(positional.Evaluate("42"), Is.EqualTo(42));
            Assert.That(((RecordValue)selective.Evaluate(record)!)["age"], Is.EqualTo(42));
            Assert.That(
                typeof(Coerce).GetConstructors().Select(constructor => constructor.GetParameters().Single().ParameterType),
                Is.EquivalentTo(new[] { typeof(Type[]), typeof(CoercionMapping[]) }));
        });
    }

    [Test]
    public void Coerce_MissingRecordField_PreservesRecord()
        => Assert.That(
            ValueFormatter.Format(TestExpression.Create("coerce(missing -> :integer)").Evaluate(new RecordValue())),
            Is.EqualTo("{}"));

    [Test]
    public void Coerce_FailedConversion_ReturnsNull()
        => Assert.That(TestExpression.Create("coerce(:integer)").Evaluate("abc"), Is.Null);

    [TestCase(-1, "#less")]
    [TestCase(0, "#equal")]
    [TestCase(1, "#greater")]
    [TestCase(-1.0, "#less")]
    [TestCase(1.0, "#greater")]
    public void CoerceOrdering_ExactNumericValue_ReturnsOrdering(object value, string expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(ValueFormatter.Format(new CoerceOrdering().Evaluate(value)), Is.EqualTo(expected));
            Assert.That(
                ValueFormatter.Format(new Coerce(typeof(OrderingValue)).Evaluate(value)),
                Is.EqualTo(expected));
        });
    }

    [Conformance]
    public void CoerceOrdering_Valid(decimal value, string expected)
        => Assert.That(ValueFormatter.Format(new CoerceOrdering().Evaluate(value)), Is.EqualTo(expected));

    [TestCase(-2)]
    [TestCase(2)]
    [TestCase(0.5)]
    [TestCase("1")]
    [TestCase(true)]
    [TestCase(null)]
    public void CoerceOrdering_OtherValue_ReturnsNull(object? value)
        => Assert.That(new CoerceOrdering().Evaluate(value), Is.Null);

    [Test]
    public void CoerceOrdering_UnrelatedSemanticTargets_ReturnNull()
    {
        Assert.Multiple(() =>
        {
            Assert.That(TestExpression.Create("coerce(:text)").Evaluate(OrderingValue.Less), Is.Null);
            Assert.That(TestExpression.Create("coerce(:boolean)").Evaluate(OrderingValue.Equal), Is.Null);
            Assert.That(TestExpression.Create("coerce(:date)").Evaluate(OrderingValue.Greater), Is.Null);
        });
    }

    [TestCase("coerce(:integer, :text)", "42")]
    [TestCase("coerce(:integer)", "{name := \"Bob\"}")]
    [TestCase("coerce(name -> :text)", "T(\"Bob\", \"42\")")]
    public void Coerce_UnknownInputShape_InvalidAtEvaluation_ThrowsStructuralValidationError(
        string expression,
        string input)
    {
        var value = input.StartsWith("T(") || input.StartsWith('{')
            ? new ParameterValueConverter().Parse(input)
            : input;
        Assert.That(
            () => TestExpression.Create(expression).Evaluate(value),
            Throws.TypeOf<StructuralValidationException>());
    }

    [TestCase("\"42\" | coerce(:integer, :text)")]
    [TestCase("trim | coerce(:integer, :text)")]
    [TestCase("T(\"Bob\", \"42\") | coerce(name -> :text)")]
    [TestCase("{name := \"Bob\"} | coerce(:text)")]
    public void Coerce_KnownInputShape_InvalidAtBinding_ThrowsBindingError(string expression)
        => Assert.That(() => TestExpression.Create(expression), Throws.TypeOf<BindingException>());

    [TestCase(
        "T(\"Bob\", \"42\") | coerce(:text, :integer, :boolean)",
        "T(\"Bob\", 42)")]
    [TestCase(
        "T(\"Bob\", \"42\") | coerce($2 -> :integer)",
        "T(\"Bob\", \"42\")")]
    public void Coerce_UnavailableTuplePositions_AreIgnored(string expression, string expected)
        => Assert.That(
            ValueFormatter.Format(TestExpression.Create(expression).Evaluate(null)),
            Is.EqualTo(expected));

    [Test]
    public void Coerce_PairToTuple_MaterializesOrdinaryTuple()
        => Assert.That(
            TestExpression.CreateClosed("(\"USA\" => 42) | coerce(:tuple)").Evaluate(null),
            Is.TypeOf<Expressif.Values.TupleValue>().And.EqualTo(new TupleValue("USA", 42m)));

    [Test]
    public void Coerce_GroupToTuple_UsesKeyAndValuesPositions()
        => Assert.That(
            new Coerce(typeof(TupleValue)).Evaluate(new GroupValue("USA", new[] { 1, 2 })),
            Is.TypeOf<Expressif.Values.TupleValue>().And.EqualTo(new TupleValue("USA", new[] { 1, 2 })));

    [Conformance]
    public void CoerceNumeric_Valid(object? value, decimal? expected)
        => Assert.That(new CoerceNumeric().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceInt_Valid(object? value, int? expected)
        => Assert.That(new CoerceInt().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceText_Valid(object? value, string? expected)
        => Assert.That(new CoerceText().Evaluate(value), Is.EqualTo(expected));

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t\r\n")]
    public void CoerceText_EmptyOrWhitespaceString_PreservesValue(string value)
    {
        IFunction<string, string?> typed = new CoerceText();

        Assert.Multiple(() =>
        {
            Assert.That(new CoerceText().Evaluate(value), Is.EqualTo(value));
            Assert.That(typed.Evaluate(value), Is.EqualTo(value));
        });
    }

    [Conformance]
    public void CoerceBoolean_Valid(object? value, bool? expected)
        => Assert.That(new CoerceBoolean().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceDate_Valid(object? value, DateOnly? expected)
        => Assert.That(new CoerceDate().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceTime_Valid(object? value, TimeOnly? expected)
        => Assert.That(new CoerceTime().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceTime_Valid_DateOnly(DateOnly value, TimeOnly expected)
        => Assert.That(new CoerceTime().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void CoerceDatetime_Valid(object? value, DateTime? expected)
        => Assert.That(new CoerceDateTime().Evaluate(value), Is.EqualTo(expected));

    [Test]
    public void CoerceFunctions_ImplementTypedAndUntypedContracts()
    {
        IFunction<object?, decimal?> typed = new CoerceNumeric();
        IFunction untyped = typed;

        Assert.Multiple(() =>
        {
            Assert.That(typed.Evaluate("42.7"), Is.EqualTo(42.7m));
            Assert.That(untyped.Evaluate("42.7"), Is.EqualTo(42.7m));
        });
    }

    [TestCase("coerce-numeric", "42.7", typeof(decimal))]
    [TestCase("coerce-int", "42", typeof(int))]
    [TestCase("coerce-text", 42, typeof(string))]
    [TestCase("coerce-boolean", "yes", typeof(bool))]
    [TestCase("coerce-date", "2026-08-19", typeof(DateOnly))]
    [TestCase("coerce-time", "14:30:00", typeof(TimeOnly))]
    [TestCase("coerce-datetime", "2026-08-19 14:30:00", typeof(DateTime))]
    public void CoerceFunctions_AreAvailableToExpressionFactory(string name, object value, Type expectedType)
    {
        var function = TestExpression.Create(name);

        Assert.That(function.Evaluate(value), Is.TypeOf(expectedType));
    }

    [TestCase(null)]
    [TestCase(0)]
    [TestCase(42.7)]
    [TestCase("yes")]
    [TestCase("abc")]
    public void CoerceBoolean_MatchesCasterTryCast(object? value)
    {
        var functionResult = new CoerceBoolean().Evaluate(value);
        var casterSuccess = new Caster().TryCast<bool>(value, out var casterResult);

        Assert.That(functionResult, Is.EqualTo(casterSuccess ? casterResult : null));
    }

    [Test]
    public void CoerceInt_Overflow_ReturnsNull()
        => Assert.That(new CoerceInt().Evaluate(long.MaxValue), Is.Null);

    [Test]
    public void NumericCoercions_UseGenericMathForEverySupportedClrNumber()
    {
        AssertNumeric((byte)42, 42m);
        AssertNumeric((sbyte)-42, -42m);
        AssertNumeric((short)-42, -42m);
        AssertNumeric((ushort)42, 42m);
        AssertNumeric(42, 42m);
        AssertNumeric(42U, 42m);
        AssertNumeric(42L, 42m);
        AssertNumeric(42UL, 42m);
        AssertNumeric(42F, 42m);
        AssertNumeric(42D, 42m);
        AssertNumeric(42M, 42m);
    }

    [Test]
    public void IntegerCoercions_RequireLosslessGenericMathConversion()
    {
        AssertInteger((short)-42, -42);
        AssertInteger(42U, 42);
        AssertInteger(42L, 42);
        AssertInteger(42F, 42);
        AssertInteger(42D, 42);
        AssertInteger(42M, 42);
        AssertInteger(42.5D, null);
        AssertInteger(long.MaxValue, null);
    }

    [Test]
    public void BooleanAndTextCoercions_UseGenericMath()
    {
        AssertBoolean(0, false);
        AssertBoolean(-1L, true);
        AssertBoolean(0M, false);
        AssertBoolean(0.5D, true);
        AssertText((byte)42, "42");
        AssertText(-42L, "-42");
        AssertText(42.5M, "42.5");
    }

    [Test]
    public void TemporalTypedContracts_MatchObjectFallback()
    {
        AssertTyped<DateTime, DateOnly?>(new CoerceDate(), new DateTime(2026, 8, 19, 12, 30, 0));
        AssertTyped<YearMonth, DateOnly?>(new CoerceDate(), new YearMonth(2026, 8));
        AssertTyped<DateOnly, DateTime?>(new CoerceDateTime(), new DateOnly(2026, 8, 19));
        AssertTyped<YearMonth, DateTime?>(new CoerceDateTime(), new YearMonth(2026, 8));
        AssertTyped<DateOnly, TimeOnly?>(new CoerceTime(), new DateOnly(2026, 8, 19));
        AssertTyped<DateTime, TimeOnly?>(new CoerceTime(), new DateTime(2026, 8, 19, 12, 30, 0));
        AssertTyped<DateOnly, string?>(new CoerceText(), new DateOnly(2026, 8, 19));
    }

    private static void AssertNumeric<T>(T value, decimal? expected)
        where T : INumber<T>
    {
        IFunction<T, decimal?> typed = new CoerceNumeric<T>();
        Assert.That(typed.Evaluate(value), Is.EqualTo(expected));
        Assert.That(new CoerceNumeric().Evaluate(value), Is.EqualTo(expected));
    }

    private static void AssertInteger<T>(T value, int? expected)
        where T : INumber<T>
    {
        IFunction<T, int?> typed = new CoerceInt<T>();
        Assert.That(typed.Evaluate(value), Is.EqualTo(expected));
        Assert.That(new CoerceInt().Evaluate(value), Is.EqualTo(expected));
    }

    private static void AssertBoolean<T>(T value, bool? expected)
        where T : INumber<T>
    {
        IFunction<T, bool?> typed = new CoerceBoolean<T>();
        Assert.That(typed.Evaluate(value), Is.EqualTo(expected));
        Assert.That(new CoerceBoolean().Evaluate(value), Is.EqualTo(expected));
    }

    private static void AssertText<T>(T value, string? expected)
        where T : INumber<T>
    {
        IFunction<T, string?> typed = new CoerceText<T>();
        Assert.That(typed.Evaluate(value), Is.EqualTo(expected));
        Assert.That(new CoerceText().Evaluate(value), Is.EqualTo(expected));
    }

    private static void AssertTyped<TIn, TOut>(IFunction<TIn, TOut> typed, TIn value)
    {
        var fallback = (IFunction<object?, TOut>)(object)typed;
        Assert.That(typed.Evaluate(value), Is.EqualTo(fallback.Evaluate(value)));
    }
}
