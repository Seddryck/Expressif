---
layout: docs
title: "broadcast"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 30
has_toc: false
permalink: /functions/array/aggregation/broadcast/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<T> →
broadcast(
    accumulator: accumulator
) → array<U>
```

Executes an accumulator once over the full input enumerable, then returns the final accumulated value repeated once for each input element. Returns `null` when the input is not an enumerable or is a string.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `accumulator` | `accumulator` | Yes | Factory that creates the accumulator instance used for the broadcast execution. |



## Examples

{% raw %}
```expressif
{1, 2, 3} | broadcast(sum) → {6, 6, 6}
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
- Dependency: `whole-input` <span class="semantics-info" title="An output depends on the complete visited input." aria-label="Dependency definition: An output depends on the complete visited input.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the array entering this call.

- **`accumulator`:** The selected accumulator receives each incoming array element through its accumulation lifecycle; the accumulator factory is not recreated for each element.


## Behavior

Reads the entire pipeline once before the first result. It retains the accumulator state and count, then repeats the final snapshot without building an output array.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** `array-to-broadcast`
{: .member-reference }
