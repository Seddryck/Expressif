---
layout: docs
title: Evaluate an expression
parent: .NET SDK
nav_order: 20
description: Evaluate Expressif expressions from C# and supply input and context values.
---

Create an expression from its Expressif source, then pass the value to transform to `Evaluate(...)`:

```csharp
var environment = ExpressifEnvironment.Default;
var normalizeName = environment.CreateExpression("trim | upper");

var firstResult = normalizeName.Evaluate("  Nikola Tesla  ");
var secondResult = normalizeName.Evaluate("  Ada Lovelace  ");
```

`CreateExpression(...)` parses the source against the environment's registered libraries and returns an executable `IExpression`. Parsing happens only once; the same object can then transform any number of values. Here, `firstResult` is `"NIKOLA TESLA"` and `secondResult` is `"ADA LOVELACE"`.

The two calls play different roles:

- `environment.CreateExpression("trim | upper")` defines what to do and which library snapshot supplies the operators.
- `Evaluate("  Nikola Tesla  ")` supplies the value on which to do it.

`Evaluate(...)` accepts any supported .NET value and returns `object?` because different expressions can produce different types. Check or cast that result when your C# code needs a specific type:

```csharp
if (firstResult is string normalizedName)
    Console.WriteLine(normalizedName);
```

See [Expressions](../../language/expressions/) for the Expressif pipeline and function-call syntax.

## Consume mapped results

`map` returns a lazy sequence even when you supply an array or use an array literal. The transformation runs once for each element requested during enumeration. A caller that only needs the first value can stop there.

```csharp
var doubleValues = environment.CreateExpression("map(multiply(2))");
var result = (IEnumerable<object?>)doubleValues.Evaluate(new[] { 1, 2, 3 })!;
var firstValue = result.First(); // 2, with only one transformation
```

If your code previously cast a mapped result directly to `object[]`, call `ToArray()` on the sequence to take a snapshot. Enumerating again can repeat work and reflect changes to a mutable source. Handle element-level errors where you enumerate the result.

```csharp
var amounts = environment.CreateExpression("map(.amount)");
using var reader = command.ExecuteReader();
var snapshot = ((IEnumerable<object?>)amounts.Evaluate(reader)!).ToArray();
```

For an `IDataReader`, each requested row supplies a separate record to the transformation. Here `.amount` reads that row’s `amount` column. Database nulls become Expressif nulls. Keep the reader open until you finish enumerating and dispose it yourself. A forward-only reader cannot replay previous rows.

## Consume deferred array operators

The same enumeration rules apply to `filter`, `flat-map`, `compact`, `substitute`, `fill`, `map-over`, `map-with`, `generate`, `unpivot`, `explode` and `explode-outer`. Selection by prefix, slice or tail, `scan`, `lag`, `lead`, `chunk`, the four joins, `broadcast` and set operations other than `symmetric-difference` also produce sequences. Argument validation can still fail during `Evaluate`. Catch element and source errors around enumeration.

For example, the following pipeline stops after finding two matching values. To keep those values for later, take a snapshot while the input is available.

```csharp
var select = environment.CreateExpression("filter(greater-than(1)) | map(add(1)) | first-elements(2)");
var values = (System.Collections.IEnumerable)select.Evaluate(new[] { 1, 2, 3, 4 })!;
var snapshot = values.Cast<object?>().ToArray(); // 3, 4
```

For typed .NET calls, `Generate` now returns `IEnumerable<object?>`. The output contracts for `Unpivot`, `Explode` and `ExplodeOuter` use `IEnumerable<RecordValue>`. Replace array indexing with enumeration or call `ToArray()` once before indexing. Recompile callers using the changed signatures.

`Zip` and `ZipPadded` now accept `Func<System.Collections.IEnumerable?>`. Existing `Func<object?[]>` providers work through delegate covariance. You can also supply an `int[]` or a forward-only iterator. The second argument is evaluated once in the enclosing context. Plain text does not become a sequence of characters. `zip` checks the second input first, so it can read one unused value from that side when the pipeline ends first. `zip-padded` continues until both sides end.

A deferred result can still require substantial work before the first item. Joins index the right side, `complement` indexes the pipeline, and `last-elements` and `broadcast` need the end of the pipeline for nonempty results. `chunk-while` remains eager so any non-Boolean decision can return null for the entire call. `zip-cycle` materializes its inputs for replay.

## Supply variables

Variables hold values that are not part of the input itself, such as a user preference or application setting. Create the expression first, then attach an `EvaluationContext` containing those values:

```csharp
var expression = environment.CreateExpression("append(@suffix)");

var context = EvaluationContext.CreateBuilder()
    .AddValue("suffix", " Nikola!")
    .Build();

var configuredExpression = expression.WithContext(context);
var result = configuredExpression.Evaluate("Hello");
```

`result` is `"Hello Nikola!"`. The evaluation context stores the name as `suffix`; the Expressif source refers to it as `@suffix`.

`WithContext(...)` returns a new expression. It does not modify the original one. This lets the application reuse one parsed expression with different immutable contexts:

```csharp
var expression = environment.CreateExpression("append(@suffix)");

var excited = expression.WithContext(EvaluationContext.CreateBuilder()
    .AddValue("suffix", "!")
    .Build());

var questioning = expression.WithContext(EvaluationContext.CreateBuilder()
    .AddValue("suffix", "?")
    .Build());

var first = excited.Evaluate("Really");       // "Really!"
var second = questioning.Evaluate("Really"); // "Really?"
```

`Build()` snapshots the registrations into an immutable `EvaluationContext`. An expression configured this way can be evaluated concurrently.

Use `AddProvider(...)` for a value that must be resolved once at the start of each top-level evaluation:

```csharp
var context = EvaluationContext.CreateBuilder()
    .AddProvider("current-date", start => clock.Today)
    .AddProvider("input-type", start => start.Input?.GetType().Name)
    .Build();
```

All providers are materialized once per `Evaluate(...)` call, in registration order. Repeated references during that evaluation observe the same value. A later evaluation materializes them again. Providers receive the top-level input through `EvaluationStartContext.Input`; exceptions propagate directly, and deferred results retain the materialized values while they are enumerated. When the same context is used by concurrent evaluations, its provider delegates may also run concurrently and must be thread-safe.

For typed builder arguments that must inspect the current invocation scope, use `Argument.From<T>(...)` with `ArgumentEvaluationContext`. Host values, once-per-evaluation providers, and per-argument providers deliberately have different lifetimes.

## Evaluate structured .NET values

Pass a structured value directly to `Evaluate(...)`. Expressif can read fields from dictionaries and supported .NET objects:

```csharp
var formatName = environment.CreateExpression(".name | trim | append(^.suffix)");

var input = new Dictionary<string, object?>
{
    ["name"] = "Ada Lovelace  ",
    ["suffix"] = " (mathematician)"
};

var result = formatName.Evaluate(input);
```

`result` is `"Ada Lovelace (mathematician)"`. For this outer expression, the input passed to `Evaluate(...)` is the expression root, so `^.suffix` still refers to that record after `.name` changes the value flowing through the pipeline. When a function invokes a nested expression, the value passed to the nested expression becomes its own root.

Each call receives its own evaluation frame. The same expression can therefore process several inputs—including concurrent inputs—without one call replacing another call's expression root.

## Format structured results

`ValueFormatter` renders evaluation results with Expressif scalar and structured-value
syntax. Compact output is the default. Request pretty output when inspecting nested
values, including from the Visual Studio Watch or Immediate window:

```csharp
var compact = ValueFormatter.Format(result);
var pretty = ValueFormatter.Format(result, ValueFormat.Pretty);
var fourSpaces = ValueFormatter.Format(result, ValueFormat.Pretty, "    ");
```

Pretty output writes each structured element on its own line and uses two spaces per
nesting level. Empty structures remain on one line. Formatting does not change the
underlying result.

Use `ValueFormattingOptions` for hybrid pretty output. `InlineValueTypes` contains
the exact runtime types that may remain inline, and `PreferredLineWidth` includes
the indentation and other text already written on the current line:

```csharp
var hybrid = ValueFormatter.Format(result, new ValueFormattingOptions
{
    Format = ValueFormat.Pretty,
    InlineValueTypes = new HashSet<Type> { typeof(TupleValue) },
    PreferredLineWidth = 100,
});
```

For each eligible value, the formatter measures the complete compact subtree. If it
fits, the subtree is emitted atomically on one line. If it does not, that value uses
the normal pretty layout and eligible descendants are considered independently.
Compact formatting ignores the inline policy. Leaving `InlineValueTypes` empty
preserves the standard pretty output.

See [References](../language/references.md) for field, variable, and expression-root syntax. See [Advanced expressions](../language/advanced.md) for nested expressions and other language features.
# Function observation

An expression observer creates one observation for each parse, bind, or evaluation operation. Return
`null` for stages that are not supported. To inspect function boundaries, make the evaluation
observation implement `IFunctionObserver`:

```csharp
sealed class FunctionMetricsObserver : IExpressionObserver
{
    public IExpressionObservation? Create(ExpressionObservationStage stage)
        => stage == ExpressionObservationStage.Evaluate ? new Evaluation() : null;

    private sealed class Evaluation : IExpressionObservation, IFunctionObserver
    {
        public void OnCompleted(FunctionObservationContext function, object? input, object? output)
            => Console.WriteLine($"{function.Id}: {function.CanonicalName} completed");

        public void OnFailed(FunctionObservationContext function, object? input, Exception exception)
            => Console.WriteLine($"{function.Id}: {function.CanonicalName} failed");

        public void Complete() { }
        public void Fail(Exception exception) { }
        public void Dispose() { }
    }
}

var observer = new FunctionMetricsObserver();
var factory = environment.CreateExpressionFactory(observer: observer);
var expression = factory.Create("trim | upper");
var result = expression.Evaluate("  hello  ");
```

`OnCompleted` runs after a function returns and `OnFailed` after it throws.
`FunctionObservationContext.Id` distinguishes repeated and nested bound nodes, while `Function`
contains the canonical operator identity. `ExpressionFactory` automatically activates the evaluation
observation while `Evaluate` is running.

Use `ExpressionObservers.Combine(first, second)` to combine observers. Lifecycle and detail callbacks
run in registration order; observations are disposed in reverse order. Combining no observers returns
`null`, and combining one returns that observer unchanged.

Hosts that own a wider operation can create and activate an observation directly. Keep both the
observation and activation alive until deferred results have been enumerated and output has been
written:

```csharp
using var observation = observer.Create(ExpressionObservationStage.Evaluate);
using var activation = observation?.Activate();

try
{
    var result = expression.Evaluate(input);
    WriteResult(result); // Include deferred enumeration in the observation.
    observation?.Complete();
}
catch (Exception exception)
{
    observation?.Fail(exception);
    throw;
}
```

Activations are scoped and nest safely: disposing an inner activation restores the outer observation.
The host owns completion, failure, disposal, and the lifetime of lazy results. An activation never
completes or disposes its observation.

Observers are passive: they must not mutate the input or output references they receive. They can
see raw values, so implementations are responsible for thread safety and for protecting, retaining,
and disposing of sensitive data. Each function is invoked exactly once, observer exceptions are
isolated from the authoritative result or failure, and lazy results are never enumerated merely for
observation. When no active observation exposes a detail capability, evaluation takes the direct path.
