---
layout: docs
title: "map"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 80
has_toc: false
permalink: /functions/array/map/
tags:
  - functions
  - array
generated: true
---

```
array<T> →
map(
    transformation: expression
) → array<U>
```

Lazily applies a transformation to each requested input element in order. Each visited element produces one result. Returns `null` for unsupported input.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `transformation` | `expression` | Yes | Expression creating the transformation applied to each input item. |



## Examples

{% raw %}
```expressif
{1, 2, 3} | map(add(1)) → {2, 3, 4}
!{"BE" => 100, "FR" => 80} | map(tuple($key, $value)) → {T("BE", 100), T("FR", 80)}
```
{% endraw %}


## Value shape

- Pipeline input: `array<T>`
- Returns: `array<U>`
- `transformation`: Receives `T` and returns `U`.
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `preserved` <span class="semantics-info" title="The output contains the same number of elements as the visited input." aria-label="Cardinality definition: The output contains the same number of elements as the visited input.">i</span>
- Dependency: `per-element` <span class="semantics-info" title="An output element depends only on its corresponding visited input element." aria-label="Dependency definition: An output element depends only on its corresponding visited input element.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits elements of the collection supplied to this `map` call in source order as results are requested. Each dictionary entry is a pair and each data reader row is a record.

- **`transformation`:** Evaluated once per requested element during enumeration, with that element as its context. For a record, `.field` reads that record, and for a dictionary pair, `$key` and `$value` read its components.


## Behavior

The result stays lazy even for an array literal. The consumer can enumerate a prefix or materialize a snapshot. Dictionary entries retain their key and value in dictionary order. An empty input yields an empty sequence.

**Kind:** Function  
**Scope:** `array`  
**Aliases:** `map`
{: .member-reference }
