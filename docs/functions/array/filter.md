---
layout: docs
title: "filter"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 50
has_toc: false
permalink: /functions/array/filter/
tags:
  - functions
  - array
generated: true
---

```
array<T> →
filter(
    predicate: predicate
) → array<T>
```

Applies a predicate expression to each input item and returns only items for which the predicate evaluates to `true`. Returns `null` when the input is not an enumerable or is a string.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `predicate` | `predicate` | Yes | Expression defining the predicate applied to each input item. |



## Examples

{% raw %}
```expressif
{1, 2, 3} | filter(greater-than(1)) → {2, 3}
{{active:=#true}, {active:=#false}} | filter(.active) → {{active:=#true}}
!{"BE" => 100, "FR" => 80} | filter($value | greater-than(90)) → {("BE" => 100)}
```
{% endraw %}

## Value shape

- Pipeline input: `array<T>`
- Returns: `array<T>`
- `predicate`: Receives `T` and returns `boolean`.
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `non-increasing` <span class="semantics-info" title="The output contains no more elements than the visited input." aria-label="Cardinality definition: The output contains no more elements than the visited input.">i</span>
- Dependency: `per-element` <span class="semantics-info" title="An output element depends only on its corresponding visited input element." aria-label="Dependency definition: An output element depends only on its corresponding visited input element.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the array or each pair of the dictionary supplied as pipeline input to this filter call, in enumeration order.

- **`predicate`:** Evaluated once per visited element, with that element as its context. For dictionary input, $key and $value resolve to the key and value of the visited pair.


## Behavior

**Argument form — `predicate`:** A predicate call, such as `greater-than(1)`, or an open expression that produces a Boolean, such as `.active`. A bare Boolean literal such as `#true` is not accepted.

**Element binding:** The predicate runs once for each visited element of the array supplied as pipeline input to this `filter` call. At the start of the predicate, `.field` reads that element's field. In `.lines | filter(.active)`, the inner predicate receives a line from the `.lines` array, not the surrounding record.

**Dictionary traversal:** A dictionary supplies its pairs directly, in dictionary order. The predicate receives each pair as its context; $key and $value access that pair. The result is an ordinary array of unchanged selected pairs. An empty dictionary produces an empty array.

Filtering reads only until the next requested match. Unvisited elements do not run the predicate.

**Kind:** Function  
**Scope:** `array`  
**Aliases:** `filter`
{: .member-reference }
