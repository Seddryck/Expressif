---
title: Values and types
parent: Expressif language
nav_order: 4
description: Learn the values, literals, scalar types, structured types, and type relationships used by Expressif.
---

Every Expressif expression operates on values, and every value has a type.

You usually do not need to declare those types explicitly. You do need to understand them because functions specify which input and parameter types they accept.

## Literal values

Common values can be written directly in an expression.

| Type | Literal syntax | Example |
|---|---|---|
| text | A value enclosed in double quotes | `"hello"` |
| empty text | `#empty` | `#empty` |
| blank text | `#blank` | `#blank` |
| integer | Digits, optionally preceded by a sign | `10` or `-10` |
| decimal | Digits with a `.` decimal separator, optionally preceded by a sign | `10.1` or `-10.1` |
| boolean | `#true` or `#false` | `#true` |
| ordering | `#less`, `#equal`, or `#greater` | `#less` |
| null | `#null` | `#null` |
| aggregated dimension | `#all` | `#all` |
| date | `#"yyyy-MM-dd"` or `#"yyyy-MM-dd":date` | `#"2025-12-16"` |
| datetime | `#"yyyy-MM-ddTHH:mm:ss"` or `#"yyyy-MM-ddTHH:mm:ss":datetime` | `#"2025-12-16T14:30:00"` |
| datetimeoffset | `#"yyyy-MM-ddTHH:mm:ss+HH:mm"` or `#"yyyy-MM-ddTHH:mm:ssZ"` | `#"2025-12-16T14:30:00+02:00"` |
| time | `#"HH:mm:ss"` or `#"HH:mm:ss":time` | `#"14:30:00"` |
| duration | `#"P[nD][T[nH][nM][nS]]"` | `#"P2DT3H30M"` |

Numeric and temporal literals use invariant notation: the decimal separator is always `.`, and temporal components use the formats shown above. Quotation marks are part of the syntax for text and temporal literals.
The `:date`, `:datetime`, `:datetimeoffset`, and `:time` suffixes are optional for these built-in formats. An explicit suffix is preserved when an expression is serialized; custom or ambiguous quoted literals require a suffix.

An explicit UTC offset, including `Z`, selects `datetimeoffset`. The literal retains its local clock time and offset. For example, `#"2025-12-16T14:30:00+02:00"` retains 14:30 and +02:00.

Offset-aware arithmetic preserves the offset and calendar operations use local date and clock components. Comparison, ordering and hashing use the represented instant. An offsetless datetime must be explicitly converted before comparing it with an offset-bearing value.

Use `set-to-offset("+02:00")` to assign an offset without changing the clock, or `to-offset("+02:00")` to convert an instant to a different offset. `coerce-datetimeoffset` parses text containing an explicit offset. `coerce-datetime` discards the offset and preserves the local clock, while `datetimeoffset-to-utc-datetime` returns the UTC clock components. `coerce-date`, `coerce-time` and `coerce-text` extract the local date, time or offset-preserving text.

In v3.0, existing literals with explicit offsets retain their offsets. Expressions that depended on automatic UTC normalization can use `datetimeoffset-to-utc-datetime` for the previous UTC clock representation.

## Scalar types

The main scalar type families can be viewed as:

```mermaid
flowchart TD
    A[Scalar] --> B[text]
    A --> C[boolean]
    A --> L[ordering]
    A --> D[numeric]
    D --> E[integer]
    D --> F[decimal]
    A --> G[temporal]
    G --> H[date]
    G --> I[datetime]
    G --> J[time]
    G --> M[datetimeoffset]
    A --> K[duration]
```

### Text

Text values represent strings.

```expressif
"Alice"
"BE"
"2026-Q3"
```

Expressif also provides two named text literals:

```expressif
#empty
#blank
```

`#empty` represents text containing no characters. `#blank` represents text that is empty or contains only whitespace characters.

Functions such as trimming, padding, casing, matching, or splitting operate on text.

### Boolean

Boolean values are:

```expressif
#true
#false
```

Predicates produce booleans, and logical operators combine them.

### Numeric

`numeric` is the common numeric family.

Write an integer without a decimal separator and a decimal with a `.` decimal separator:

```expressif
10
-10
10.1
-10.1
```

The literals `10` and `-10` have type `integer`; `10.1` and `-10.1` have type `decimal`. A function may accept any numeric value or require one of these more specific numeric types.

### Ordering

An ordering value represents the relative order of a left-hand value compared with a right-hand value:

```expressif
#less
#equal
#greater
```

Ordering values coerce to numeric values `-1`, `0`, and `1`, respectively. The reverse coercion accepts only those three numeric values; every other value produces `#null`. Ordering values do not coerce to or from text, booleans, or temporal values.

### Temporal

Temporal values represent dates and times.

The temporal family includes:

```expressif
date
datetime
time
```

Prefix temporal literals with `#` and enclose their canonical representation in double quotes:

```expressif
#"2025-12-16"
#"2025-12-16T14:30:00"
#"14:30:00"
#"P2DT3H30M"
```

Dates use `yyyy-MM-dd`; datetimes separate the date and time with `T`; times use a 24-hour clock; and durations use ISO 8601 duration notation. These canonical forms have dedicated syntax nodes, so no type suffix is required. Duration is a distinct scalar type rather than part of the temporal family. Temporal functions can extract components, shift values, compare them, or calculate durations depending on the function. Ordinary quoted values such as `"2025-12-16"` remain text.

### Null

`#null` represents the absence of a value.

Null is important because not every transformation can always produce a meaningful non-null value. Conversion functions, missing fields, or optional data can result in null depending on the function and input.

### Aggregated dimension

`#all` represents an already-aggregated dimension value in grouping keys, such as the year position in `T("BE", #all)`. It is an ordinary literal value: reading it does not aggregate data or act as a wildcard. It is distinct from `#null` and the text value `"#all"`.

## Structured types

Expressif also works with values containing other values.

```mermaid
flowchart TD
    A[Structured values] --> B["array&lt;T&gt;"]
    A --> C["tuple&lt;...&gt;"]
    A --> D[record]
```

### Array

An array represents an ordered sequence of values. Its elements are peers: collection functions process them one after another without assigning a distinct meaning to each position.

```expressif
{1, 2, 3}
```

Arrays are commonly used with functions such as `map`, `filter`, `adjacent`, aggregation functions, and other collection transformations. An array may already contain all its elements, or its elements may become available progressively while the expression consumes the sequence. A function may therefore process an array element by element, keep a limited amount of intermediate state, reduce it to one value, or collect the complete result when its behavior requires that.

### Tuple

A tuple is a positional value with a fixed, known number of elements. Each position can have its own meaning and is directly accessible.

Conceptually:

```expressif
T("Alice", 42)
```

Tuple elements are addressed by position rather than by field name. Tuples are useful for compact structures such as pairs, coordinates, intermediate comparison results, and argument-like contexts.

### Converting between tuples and arrays

Tuples and arrays remain distinct types, but a tuple can be coerced to an array when a function expects an array. The tuple positions become array elements in the same order:

```expressif
T(1, 2, 3) | map(add(1))
```

returns the array `{2, 3, 4}`. The result is an array, not a tuple: applying an array operation does not preserve the tuple's positional structure.

The opposite conversion is never implicit. An array does not acquire positional structure merely because it currently contains a small or known number of elements. Use `to-tuple` when that structure is required:

```expressif
{1, "A", #true} | to-tuple
```

returns `T(1, "A", #true)`. `to-tuple` consumes the array and creates a tuple containing the same elements in the same order. Nested values are preserved; nested arrays are not recursively converted.

### Record

A record contains named fields.

Conceptually:

```expressif
{name:="Alice", age:=42}
```

Fields can be accessed by name:

```expressif
.name
.age
```

See [Structured values](structured-values.md) for construction and transformation of arrays, tuples, and records.

## Type families and specific types

Some function signatures use broad type families.

For example, a function accepting:

```expressif
numeric
```

may accept both integers and decimals.

Likewise, a function accepting a temporal supertype can work with more than one temporal value type when its semantics allow it.

This lets function contracts describe intent without multiplying equivalent overloads.

## Type inference

Expressif normally derives the type of a literal or expression from its value and from the functions involved.

For example:

```expressif
10 | add(5)
```

starts with an integer literal. The function contract determines whether the result remains an integer, becomes decimal, or is represented by a broader numeric type.

For structured expressions, types can be propagated through the expression:

```mermaid
flowchart LR
    A["record"] --> B[".amount"]
    B --> C["numeric"]
    C --> D["multiply(2)"]
    D --> E["numeric"]
```

The user should not need to annotate every intermediate value.

## Strict type inspection

Use `is-type(:type)` to test the current value against a first-class Expressif type descriptor. It accepts any input and returns a boolean. The check is strict: it never coerces the input and uses the same canonical `:type` vocabulary as type-directed coercion.

```expressif
"42" | is-type(:numeric)                    // #false
42 | is-type(:numeric)                      // #true
42 | is-type(:integer)                      // #true
#"2026-08-30" | is-type(:temporal)          // #true
#"2026-08-30" | is-type(:datetime)          // #false
#"2026-08-30T14:30:00" | is-type(:date)     // #false
```

`:numeric` includes `:integer` and `:decimal`. `:temporal` includes `:date`, `:datetime`, `:datetimeoffset`, and `:time`, while those specific temporal types remain distinct from one another. `:duration` is separate from `:temporal`. Structured values are also distinguished strictly: a tuple remains a tuple during inspection even though a function accepting an array may coerce it to an array. An array is not implicitly coerced to a tuple, and records are not treated as either arrays or tuples.

Text that resembles another type remains text until it is explicitly converted:

```expressif
"42" | is-type(:integer)    // #false
"42" | coerce(:integer)     // 42
```

Use `is-null` as the dedicated null check. A null input returns `#false` for every non-null type descriptor.

## Conversion and coercion

Sometimes a function expects a different type from the value you have.

That may require an explicit conversion function, or Expressif may support coercion according to the function and type rules. Coercion is a safe, nullable conversion: when a value cannot be converted, the result is `#null` rather than an exception.

All coercions produce `#null` for:

- `#null`, `#empty`, or `#blank` input;
- unsupported source types or invalid formats;
- numeric overflow;
- integer conversions that would lose information.

### Coercion to numeric

Numeric CLR values are converted to invariant-culture decimals when they can be represented. Numeric text is parsed and normalized through `decimal` using invariant-culture notation.

For example, coercing `"10.1"` to numeric produces `10.1`, while coercing `"hello"` to numeric produces `#null`.

### Coercion to integer

An integer conversion succeeds only when the value is exact and within the supported integer range. A fractional value, an out-of-range value, or any other conversion that would lose information produces `#null`.

### Coercion to boolean

Numeric values follow a simple rule: zero becomes `#false`, while any non-zero number becomes `#true`.

Text values accept the following representations:

| Text | Result |
|---|---|
| `"true"`, `"yes"`, or `"1"` | `#true` |
| `"false"`, `"no"`, or `"0"` | `#false` |

Other text produces `#null`. The strings `"1"` and `"0"` are accepted boolean representations; they do not limit the rule that applies to numeric values.

### Coercion to temporal types

Date, datetime, and time coercions accept compatible temporal values and strings written using invariant-culture formats. Unsupported temporal combinations and invalid date or time text produce `#null`.

Do not assume that unrelated types are interchangeable. Text containing digits, for example, remains text until a conversion rule or function turns it into a numeric value.

After a coercion produces `#null`, the next step depends on the receiving function's contract. It may propagate `#null`, replace it with a default, or handle it in another documented way.

Use `guard(expression)`, or its `*expression` shorthand, when coercion should not be used to enter an expression. The decision uses the same canonical type hierarchy as type inspection: an integer is directly compatible with `numeric`, but numeric input is not directly compatible with `text`. Incompatibility is decided before evaluation and returns the exact original value; it is not inferred from a `#null` result, because `#null` may be the legitimate result of a compatible expression.

Good Expressif expressions make these type transitions and nullable results understandable from left to right.
