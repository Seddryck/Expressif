---
title: References
parent: Expressif language
nav_order: 5
description: Learn how expressions refer to variables, constants, fields, tuple positions, and the values in scope.
---

References let an expression reach values that are already available in its evaluation context.

The most important question when reading a reference is:

> Which value does this reference start from?

## Variables

Variables are values supplied by the execution context.

A variable is referenced with `@`.

```expressif
@customer
@threshold
@country
```

Variables are useful when an expression needs information that is not part of its current pipeline value.

For example:

```expressif
@amount | greater-than(@threshold)
```

Both values come from the execution context.

## Constants

Use `@!name` to reference a named constant. The binder looks up the name in the constant catalog and stores its value in the bound expression. An unknown name fails binding, even if a variable has the same name.

The default catalog provides two decimal values. Each is rounded to the nearest value with 28 digits after the decimal point, with ties rounded to the even final digit.

| Reference | Meaning | Decimal value |
| --- | --- | --- |
| `@!pi` | Ratio of a circle's circumference to its diameter | `3.1415926535897932384626433833` |
| `@!e` | Euler's number, the base of the natural logarithm | `2.7182818284590452353602874714` |

Each reference can stand alone, supply a pipeline input, or appear in an argument.

- `10 | multiply(@!pi)` gives the circumference of a circle with diameter 10, approximately 31.41593.
- `@!e | power(2)` gives e², approximately 7.38906.

Literals such as `10`, `"hello"`, `#true`, and `#null` are written directly in the expression and need no catalog lookup.

Conceptually, variables, constants, and literals obtain their values from different places:

```mermaid
flowchart LR
    A[Execution context] --> B["@variable"]
    F[Constant catalog] --> C["@!constant"]
    D[Expression source] --> E[literal]
```

## Field references

Fields of records can be addressed by name.

```expressif
.name
.address
.amount
@customer | .address.city
```

A reference beginning with `.` starts from the current object. A reference beginning with `@name` starts again from the corresponding context variable.

A reference beginning with `^.` starts from the input of the current expression. This is useful when the current value has already changed later in the pipeline.

Chained field access is shorthand for successive field lookups:

```expressif
.field1.field2.field3
```

This is equivalent to `.field1 | .field2 | .field3`, or `field("field1") | field("field2") | field("field3")`. Each lookup uses the value returned by the previous one. A missing field, null intermediate value, or intermediate value without named fields produces `#null`.

The `field` function still reads one literal field name: `field("field1.field2.field3")` accesses a single field containing dots in its name.

Root prefixes apply only to the first lookup: `^.address.city` means `^.address | .city`, and `^^.address.city` means `^^.address | .city`. To start from a variable, use `@customer | .address.city`.

Field references are especially common inside `map`, `filter`, record construction, and predicates.

For example:

```expressif
@orders
| map(.amount)
```

Inside the projection, `.amount` refers to the amount field of the current order.

## The current object

In a pipeline, each field-access step reads the value arriving at that step. An argument expression has a separate context determined by its parameter.

Consider a `customer` variable containing an address. A nested field can be referenced directly:

```expressif
@customer | .address.city
```

The reference is evaluated from left to right. `@customer` makes the customer record current, `.address` makes its address record current, and `.city` makes the city value current.

```mermaid
flowchart LR
    A["@customer<br>customer record"] --> B[".address<br>address record"]
    B --> C[".city<br>text value"]
```

Inside a function argument, check the parameter's context. For example:

```expressif
{firstName := "Jane", lastName := "Doe"}
| .lastName
| suffix(", ")
| suffix(.firstName)
```

The incoming value for the final `suffix` call is `"Doe, "`. Its argument uses the enclosing record, so `.firstName` reads `"Jane"`. The result is:

```expressif
"Doe, Jane"
```

See [Incoming and enclosing contexts](argument-contexts.md) for diagrams explaining how argument contexts differ from the values flowing through a pipeline.

## Expression-root field references

The `^.` prefix reads a field from the input, or root, of the current expression rather than from the value currently flowing through its pipeline. Pipeline stages preserve that root; invoking a nested expression establishes a new root from the value passed to that expression.

Carets navigate expression scopes, not data-parent relationships. At the beginning
of an expression, `.field` and `^.field` can therefore read the same input; they
diverge after the pipeline advances because `.field` follows the flowing value
while `^.field` continues to read the expression input.

For example, when the customer record is the input of the expression:

```expressif
.lastName
| suffix(", ")
| suffix(^.firstName)
```

After `.lastName`, the current value is the last-name text. The expression root is still the customer record, so `^.firstName` can read its `firstName` field and the expression produces `"Doe, Jane"`.

```mermaid
flowchart LR
    A["expression root<br>customer record"] --> B[".lastName"]
    B --> C["current value<br>last-name text"]
    A --> D["^.firstName"]
    C --> E[suffix]
    D --> E
```

An expression-root field reference can also be a pipeline stage. For example, `.lastName | upper | ^.firstName` returns `firstName` from the record supplied to `.lastName`, regardless of the intermediate uppercase text.

## Tuple positions

Tuple values are addressed by position.

Expressif uses positional references such as:

```expressif
$0
$1
```

Positions are zero-based: `$0` refers to the first tuple item, `$1` to the second, and so on. This is distinct from `#n`, which reads an item by index from the persistent current object.

These are useful with functions that supply tuples or multiple related values to a nested expression.

For example, an operation over adjacent values can expose the previous and current values as tuple positions.

```mermaid
flowchart LR
    A["tuple"] --> B["$0"]
    A --> C["$1"]
```

The exact positions available depend on the function that creates the nested context.

### Explicit expression scopes

Prefix a zero-based tuple position with carets to select an expression input:

| Reference | Input selected |
| --- | --- |
| `^$1` | Current expression input, second element |
| `^^$1` | Immediately enclosing expression input, second element |
| `^^^$1` | Two enclosing expression scopes out, second element |

Each additional caret moves out exactly one expression scope. Pipeline stages and
grouping parentheses preserve the scope. Invoking a nested expression, such as
the transformation in `map` or the expression in `apply`, establishes a scope.
A nested expression with an explicit source uses that source as its input.

As pipeline stages, `$0` and `^$0` can produce different results after the
pipeline selects another tuple:

```expressif
T(10, T(20, 30)) | $1 | $0
```

The result is `20`: `$1` passes the inner tuple `T(20, 30)` to `$0`, which
reads its first element.

```expressif
T(10, T(20, 30)) | $1 | ^$0
```

The result is `10`: `^$0` reads the first element of the expression's original
input, `T(10, T(20, 30))`. The `$1` pipeline stage does not replace that root.
The two references give the same result when they select from the same tuple.

For example, given input `T(10, 20)`:

| Expression | Result |
| --- | --- |
| `apply(T(1, 2) \| ^$1)` | `2` |
| `apply(T(1, 2) \| ^^$1)` | `20` |
| `apply(T(1, 2) \| $0 \| add(^^$1))` | `21` |
| `apply(T(1, 2) \| apply(T(3, 4) \| ^^^$1))` | `20` |

The selected input stays available after pipeline transformations and is restored
when a nested invocation returns or fails. Sibling invocations have independent
inputs. These references work as pipeline stages and as function arguments;
parentheses around a reference do not add a scope.

A missing scope, a null or non-tuple input, or a position outside the selected
tuple returns `null`. A null tuple element also returns `null`. Resolution never
searches another scope for a tuple or a non-null value. The receiving function
applies its usual null handling and parameter coercion. Positions must be
non-negative integers no greater than `2147483647`; larger positions produce a
syntax diagnostic. Negative positions and `$^n` positions are not supported in
caret-qualified references.

`^$n` is the positional counterpart of `^.field`: both read the current
expression's input. `^^$n` and `^^.field` read the immediately enclosing input.
Existing unqualified `$n` and `$^n` behavior is unchanged.

## Root input and nested input

Nested expressions can change what is considered current.

Conceptually:

```mermaid
flowchart TD
    A[Root input] --> B[Outer pipeline]
    B --> C[Current collection]
    C --> D["map(...)"]
    D --> E[Current collection item]
```

Inside `map(...)`, the current object and expression root are the individual collection item. A `^.field` inside that nested expression therefore reads the mapped item, not the root of the outer expression.

When you need data from outside that nested scope, use an explicit reference rather than assuming the outer current object is still available implicitly. Carets are concise for nearby scopes; for a deliberate dependency on outer data across deeper nesting, [prefer a named input binding](input-bindings.md).

## References should make scope visible

A useful rule when reading or writing Expressif is:

- `@name` points to a variable supplied by the environment;
- `@!name` points to a constant resolved at binding time;
- `.field` starts from the current record;
- `^.field` starts from the input/root of the current expression;
- `^^.field` starts from the input/root of the enclosing expression;
- `$n` addresses a zero-based position in the current tuple-like context;
- `#n` reads a zero-based item from the persistent current object.

This makes scope visible directly in the expression.

## Enclosing expression roots

A price calculation can use a tax rate from the enclosing record:

```expressif
{taxRate := 0.20, prices := {100, 200, 50}}
| .prices
| map(multiply(^^.taxRate))
```

The result is `{20, 40, 10}`, the tax amount for each price. The `.prices` stage
supplies the prices array as pipeline input to this `map` call while preserving
the enclosing record as the outer expression's root. `map` evaluates its
transformation once per price, with that price as the nested expression's input;
`^^.taxRate` reads `0.20` from the enclosing record for each multiplication.
Using `^.taxRate` would instead look for the field on the individual price.

A nested expression can read a field from the expression that contains it by using `^^.`. This is useful when an outer expression prepares a value that every nested collection item needs:

```expressif
with(
    amounts := map(.amount),
    threshold := map(.amount) | max | divide(2),
    .amounts | filter(greater-than(^^.threshold)) | sum
)
```

The body of `with(...)` receives the temporary record containing `amounts` and `threshold`. Inside `filter(...)`, `^.threshold` would look for `threshold` on the current amount because that amount is the filter expression's root. `^^.threshold` instead reads it from the enclosing `with(...)` body root.

An enclosing-root reference uses a bare field name after `^^.`. When no enclosing expression exists, or its root does not contain the requested field, the reference evaluates to `null`.

For calculations that repeatedly depend on an outer record, a
[named input binding](input-bindings.md) is more stable than counting carets as
expression boundaries are added or removed.

## References are expressions

A reference produces a value, so it can participate in a pipeline like any other expression.

```expressif
@customer
| .name
| upper
```

```mermaid
flowchart LR
    A["@customer"] --> B[".name"]
    B --> C[upper]
    C --> D[result]
```

That consistency is what makes references easy to compose with functions.
