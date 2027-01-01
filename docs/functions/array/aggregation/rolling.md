---
layout: docs
title: "rolling"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 180
has_toc: false
permalink: /functions/array/aggregation/rolling/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<T> →
rolling(
    size: integer,
    accumulator: accumulator
) → array<U>
```

Folds each trailing frame independently and returns one result per input element in source order. Each frame ends at the current element and uses the available prefix until it reaches the requested size.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `size` | `integer` | Yes | The maximum number of elements in a frame. Zero, negative and fractional sizes raise a validation error. |
| `accumulator` | `accumulator` | Yes | The accumulator expression accepted by `fold`. |



## Examples

{% raw %}
```expressif
{1, 2, 3, 4} | rolling(2, sum) → {1, 3, 5, 7}
{1, 2, 3, 4} | window(preceding := 1, following := 0) | map($1 | fold(sum)) → {1, 3, 5, 7}
```
{% endraw %}


## Value shape

- Pipeline input: `array<T>`
- Returns: `array<U>`
- `accumulator`: Receives `T` and returns `U`.
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `preserved` <span class="semantics-info" title="The output contains the same number of elements as the visited input." aria-label="Cardinality definition: The output contains the same number of elements as the visited input.">i</span>
- Dependency: `prefix` <span class="semantics-info" title="An output at a position depends on the visited prefix ending at that position." aria-label="Dependency definition: An output at a position depends on the visited prefix ending at that position.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the array entering this call in source order.

- **`size`:** Evaluated once in the enclosing context before visiting the array supplied to this call.
- **`accumulator`:** For each visited element, a fresh accumulator receives the elements of its trailing frame from oldest to newest.


## Behavior

For size `n`, the equivalent `window` uses `n - 1` preceding elements and zero following elements. In the equivalent pipeline, `$1` selects the frame from each tuple visited by `map`. Empty arrays return an empty array. Null or non-array input returns `null`.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** None
{: .member-reference }
