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

## Execution capabilities

| Feature | Supported behavior and limits |
| --- | --- |
| Projection and aliases | One declared field path per binding, including named struct members. Select assigns the output alias. Wildcards and regex selectors are rejected. |
| Scalar functions | Canonical record field access. Other transformations and named definitions are unsupported. |
| Numeric promotion | Integer, decimal or numeric columns with exact integral or decimal storage. Greater-than and less-than bind a decimal reference literal. Use values whose common scale and precision fit Polars Decimal128. Floating point and computed arguments are outside this contract. |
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
