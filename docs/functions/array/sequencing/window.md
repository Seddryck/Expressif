---
layout: docs
title: "window"
parent: "Sequencing functions"
grand_parent: "Array functions"
nav_order: 70
has_toc: false
permalink: /functions/array/sequencing/window/
tags:
  - functions
  - array/sequencing
generated: true
---

```
array<T> →
window(
    preceding: integer = 0,
    following: integer = 0,
    partition-by?: expression,
    order-by?: expression
) → array<tuple<T, array<T>>>
```

Returns one `T(current, frame)` tuple per source element in source order. Each frame includes the current element and the available neighbours within its partition.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `preceding` | `integer` | No | The maximum number of elements before the current element in the partition. Defaults to zero. |
| `following` | `integer` | No | The maximum number of elements after the current element in the partition. Defaults to zero. |
| `partition-by` | `expression` | No | Selects the partition key. Omit to use a single partition. Omission is preserved for operator-specific handling. |
| `order-by` | `expression` | No | Selects a comparable scalar key for ascending order within each partition. Omit to retain source order. Omission is preserved for operator-specific handling. |



## Examples

{% raw %}
```expressif
{10, 20, 30} | window(1, 1) → {T(10, {10, 20}), T(20, {10, 20, 30}), T(30, {20, 30})}
{10, 20, 30, 40} | window(preceding := 2) | map($1 | average) → {10, 15, 20, 30}
{10, 20, 30, 40} | window(preceding := 1, following := 1) | filter($0 | greater-than($1 | average)) | map($0) → {40}
{{dept := "A", n := 2}, {dept := "B", n := 3}, {dept := "A", n := 1}} | window(partition-by := .dept, order-by := .n, preceding := 1) | map($1 | map(.n)) → {{1, 2}, {3}, {1}}
```
{% endraw %}


## Value shape

- Pipeline input: `array<T>`
- Returns: `array<tuple<T, array<T>>>`
- `partition-by`: Receives `T` and returns `K`.
- `order-by`: Receives `T` and returns `S`.
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `preserved` <span class="semantics-info" title="The output contains the same number of elements as the visited input." aria-label="Cardinality definition: The output contains the same number of elements as the visited input.">i</span>
- Dependency: `partition` <span class="semantics-info" title="An output depends on the elements belonging to the same partition or key." aria-label="Dependency definition: An output depends on the elements belonging to the same partition or key.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the array supplied to this `window` call in source order, evaluating the partition key before the ordering key.

- **`preceding`:** Evaluated once in the enclosing context before visiting the source elements.
- **`following`:** Evaluated once in the enclosing context before visiting the source elements.
- **`partition-by`:** Evaluated once per visited element with that element as context. For example, `.department` reads the department of that source record.
- **`order-by`:** Evaluated once per visited element with that element as context. For example, `.date` reads the date of that source record.


## Behavior

Each tuple uses zero-based positions. In a subsequent `map` or `filter`, `$0` reads the current source element and `$1` reads its materialized frame. Ordering affects the elements inside each frame. The tuples stay in source order.

Equal partition keys share a partition, including null keys. Null ordering keys sort first and ties retain source order. Frames stop at partition boundaries without padding. Negative counts and null or unsupported input return `#null`. An empty array returns an empty array.

A standalone `partition-by` would produce one array per partition. Here, `partition-by` restricts which elements can share a frame. `chunk` produces non-overlapping groups and `neighbours` describes relative positions. The proposed `rolling(size, accumulator)` shorthand folds each trailing frame, while `window` exposes the frame for reuse.

**Kind:** Function  
**Scope:** `array/sequencing`  
**Aliases:** None
{: .member-reference }
