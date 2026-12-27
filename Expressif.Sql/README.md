# Expressif.Sql

Translate an analyzed Expressif predicate into a [DubUrl.QueryModel](https://github.com/Seddryck/DubUrl.QueryModel) predicate and named parameter values. The package references Expressif.Core and DubUrl.QueryModel. It works on .NET 8, 9 and 10 without a database connection.

## Example

Reference `Expressif.Sql` and `Expressif.Library` at the same version to use the built-in vocabulary in this example.

```csharp
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Sql;
using Expressif.Syntax;

var schema = new RecordLogicalSchema(
    new Dictionary<string, LogicalSchemaField>
    {
        ["amount"] = new(new ScalarLogicalSchema("decimal", true))
    },
    AllowsAdditionalFields: false);

var syntax = ExpressionParser.Parse(".amount | greater-than(100) | is-false");
var plan = LogicalPlannerFactory.Create().Build(syntax);
var analyzed = LogicalSchemaAnalyzer.AnalyzePlan(plan, schema);
var result = PredicateTranslator.Translate(analyzed, schema);
```

`result.Predicate` is the following tree. `result.Bindings["threshold"]` contains the decimal value `100m`.

```csharp
new Not(new IsTrue(new Comparison(
    new Column("amount"),
    ComparisonOperator.GreaterThan,
    new Parameter("threshold"))))
```

Use the predicate in a QueryModel projection or filter. Pass the bindings separately to the renderer. The database provider chooses the SQL syntax and placeholder order.

## Supported plans

The first call must read a declared top-level numeric field (`integer`, `decimal` or `numeric`). The next call must be `greater-than` with a decimal literal. Zero or more `is-false` calls can follow. Translation uses the canonical calls resolved by the planner, so aliases produce the same tree.

Expressif treats a comparison against a null amount as false. `IsTrue` converts the unknown comparison result to false before negation. The example therefore matches 99, 100 and null, and excludes 101.

Pass the same declared record schema to analysis and translation. Analysis can infer additional field requirements. Translation checks the original declaration to reject unknown fields. Unsupported plans, implicit conversions and analysis diagnostics cause a `NotSupportedException`.
