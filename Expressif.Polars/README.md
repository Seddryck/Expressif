# Expressif.Polars

Use an analyzed Expressif pipeline as a Polars.NET expression, projection or filter.
Install Expressif.Polars and the matching Polars.NET.Native package for your platform
(for example, Polars.NET.Native.win-x64 or Polars.NET.Native.linux-x64, version 1.2.1).
The example also uses the Expressif package for its parser and standard library.

## Example

```csharp
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Polars;
using Expressif.Syntax;
using Polars.CSharp;

var schema = new RecordLogicalSchema(new Dictionary<string, LogicalSchemaField>
{
    ["amount"] = new(new ScalarLogicalSchema("integer", true)),
}, false);
var syntax = ExpressionParser.Parse(".amount | greater-than(12.5) | is-false");
var plan = LogicalPlannerFactory.Create().Build(syntax);
var analyzed = LogicalSchemaAnalyzer.AnalyzePlan(plan, schema);
var bound = PolarsTranslator.Translate(analyzed, schema);

using var amounts = Series.From("amount", new int?[] { 12, 13, null });
using var frame = DataFrame.FromColumns([amounts]);
using var source = frame.Lazy();
using var filtered = bound.Filter(source);
using var rows = filtered.Collect(); // 12 and null

using var second = frame.Lazy();
using var projected = bound.Select(second, "keep");
using var flags = projected.Collect(); // true, false, true
```

## Binding and execution

Like Expressif.Sql, the translator walks canonical logical calls and checks field names
and types against both analysis and the original declaration. Inferred fields alone
cannot authorize a column lookup. The result holds managed steps with bound literal
values. Each call to `CreateExpression()` builds a fresh Polars `Expr` in pipeline order.
Use it directly in a larger Polars query, or call `Select` or `Filter` as above.
Only the caller decides when to collect the query.

Unsupported plans throw `NotSupportedException` during translation. A non-Boolean
filter is rejected when applying the binding. A successful projection can contain
nulls. There is no client-side evaluation. Callers must supply a physical frame
matching the declared schema. Polars resolves actual columns when planning the query.

## Arithmetic

The default translation accepts exact arithmetic such as
`.amount | add(2, 3) | multiply(0.5) | greater-than(10)`. Each row supplies the
pipeline input. Arguments are numeric literals bound once. Here the first call
adds six to each amount before multiplication and comparison. Null input stays
null through arithmetic, then the comparison returns false.

For a pipeline such as `.amount | divide(3) | square-root`, explicitly allow native
Float64 operations. The two-argument overload rejects calls requiring this option.

```csharp
var root = LogicalPlannerFactory.Create().Build(
    ExpressionParser.Parse(".amount | divide(3) | square-root"));
var binding = PolarsTranslator.Translate(
    LogicalSchemaAnalyzer.AnalyzePlan(root, schema), schema,
    allowApproximateArithmetic: true);
Console.WriteLine(binding.UsesApproximateArithmetic); // True
using var expression = binding.CreateExpression();
```

All operations run in Polars. No managed callbacks are installed. The option
permits approximation only where needed. Once a step produces Float64, later
arithmetic and comparisons can be affected by rounding. The binding reports
this even if the final result is Boolean. Use finite inputs within the function's
domain. Float64 overflow and invalid powers can produce infinity or NaN.

| Functions | Native translation |
| --- | --- |
| `add`, `subtract`, `increment`, `decrement`, `multiply`, `absolute`, `oppose`, `sign` | Exact arithmetic. The optional repetition count on add and subtract must fit Int32. |
| `divide`, `percent-change` | Multiply by the decimal reciprocal when representable. Otherwise require Float64 opt-in. A zero divisor or previous value produces null. |
| `greatest-common-divisor`, `lowest-common-multiple` | Use an Int32 literal and exact inputs. Fractional or out-of-range rows yield null. GCD of two zeros is null. The absolute operands must fit Int32. |
| `square-power`, `cube-power`, `power` | Decimal exponentiation by squaring for non-negative integer exponents. Negative or fractional exponents require Float64 opt-in. |
| `invert`, `square-root`, `cube-root`, `nth-root` | Require Float64 opt-in, except that a zero root degree always yields null. Inverting zero and taking an even root of a negative value yield null. |

For example, `.amount | square-power` and `.amount | power(2)` both yield
`15241578750190521` for `123456789`. The Expressif runtime uses the same
multiplication order. A zero exponent returns one for every non-null input,
including zero. A null input remains null. Polars binds the exponent from the
literal once and uses each row's pipeline value as the base.

For decimal powers, `Select`, `Filter` and `CreateExpression(source)` can resolve
the input scale from the lazy schema without reading rows into managed memory.
The result scale is the input scale times the exponent, capped at 28.
Without a source, `CreateExpression()` reserves 28 fractional digits for powers
of unknown-scale decimals. Use the source overload for larger integral results.
Exact agreement requires intermediate products representable at the chosen
scale in both decimal types. Overflow and rounding outside this range can differ.

Keep all exact intermediate results within .NET decimal and Polars Decimal128
precision and scale. The translator tracks fractional digits from integer input.
For decimal or numeric input the logical schema lacks a physical scale, so
fractional multiplication reserves 28 decimal places, leaving ten integral
digits. This also applies to multiplication by a fractional reciprocal. Wider
products can overflow. Explicit casts and computed arguments are unsupported.

## Rounding

All five functions in `numeric/rounding` run as native Polars expressions.
Each uses the current row's pipeline value and preserves nulls. The translator
binds literal arguments once. Rounding an exact input keeps decimal arithmetic.
If an earlier step used Float64, the binding still reports approximation.

| Function | Behavior |
| --- | --- |
| `ceiling`, `floor` | Round toward positive and negative infinity respectively. For -1.2 the results are -1 and -2. |
| `integer`, `round(0)` | Round to the nearest integer, with ties going to the even integer. Both 1.5 and 2.5 become 2. |
| `round(2)` | Round to the requested fractional precision using ties to even. The digits literal must be an integer from 0 through 28. |
| `clip(-1.25, 2.5)` | Return the lower bound if the input is below it, otherwise the upper bound if the input exceeds it. All other inputs pass through. The lower bound is checked first even when bounds are reversed. |

For example, `.amount | round(2) | greater-than(1.24)` returns false for 1.245
and true for 1.255. The `numeric-to-` aliases resolve to the same functions.

## Arithmetic predicates

Each predicate tests the numeric pipeline value for the current row. The translator
binds numeric literal arguments once. All four predicates return false for null
before any following negation. Use them with exact integer or decimal inputs.
Translation rejects a preceding Float64 step even when approximation is enabled,
because rounding can change a remainder test.

| Predicate | Condition |
| --- | --- |
| `is-even` | Remainder on division by two is zero. |
| `is-odd` | Remainder on division by two is nonzero, including for fractional inputs such as 1.5. |
| `is-divisible-by(3)` | Remainder on division by the given divisor is zero. |
| `has-remainder(3, -1)` | Signed remainder equals the second argument. A nonzero remainder takes the sign of the input. |

For example, `.amount | has-remainder(-3, -1)` matches -4 and rejects 4.
The aliases `even`, `odd`, `divisible-by` and `modulo` use the same bindings.
Expressif throws for a zero divisor on non-null input, so Polars translation
rejects zero divisors up front.

## Execution capabilities

| Feature | Supported behavior and limits |
| --- | --- |
| Projection and aliases | One declared field path per binding, including named struct members. Select assigns the output alias. Wildcards and regex selectors are rejected. |
| Scalar functions | Record field access and the arithmetic and rounding functions above. Named definitions are unsupported. |
| Arithmetic predicates | Parity, divisibility and signed remainder tests on exact numeric inputs with literal arguments. |
| Numeric promotion | Integer, decimal or numeric columns with exact integral or decimal storage. Greater-than and less-than bind a decimal reference literal. Use values whose common scale and precision fit Polars Decimal128. Approximate arithmetic requires explicit opt-in. |
| Boolean and null logic | Comparisons yield false for null before subsequent predicates. is-true and is-false both yield false on a null Boolean. is-null supports non-text scalar fields. Expressif also recognizes a special text marker, so text null tests are rejected. |
| Text and temporal | Text, date and datetime pass through unchanged. No text transformations, temporal arithmetic, timezone conversion or casts. |
| Arrays and structs | Named struct traversal to a supported scalar only. No array traversal, whole-struct projection or explode. |
| Filtering | A Boolean expression filters the supplied LazyFrame. Only true retains a row. |
| Sort, grouping and joins | Unsupported. The translator accepts scalar pipelines and does not infer relational operations. |

## Ownership and Arrow

The managed binding can be reused and needs no disposal. Dispose expressions returned
by `CreateExpression()`, frames, series and collected results. The helpers dispose
their temporary expressions. They do not collect the source or enumerate managed rows.
For an existing DataFrame use `Lazy()`. For an Arrow batch or stream, use Polars.NET
`DataFrame.FromArrow(batch)` or `DataFrame.FromArrowStream(stream)` before calling
`Lazy()`. Stream import consumes the stream and can materialize data or adapt memory
layouts. Keep the Arrow input alive through import and follow the provider's disposal
contract. The binding itself never takes ownership of Arrow resources.
