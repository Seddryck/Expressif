---
layout: docs
title: "compact"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 30
has_toc: false
permalink: /functions/array/compact/
tags:
  - functions
  - array
generated: true
---

```
array<T> →
compact() → array<T>
```

Removes null elements while preserving the order and duplicates of the remaining elements. Returns `#null` for null or unsupported input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
{1, #null, 2, #null, 3} | compact → {1, 2, 3}
```
{% endraw %}


## Value shape

- Pipeline input: `array<T>`
- Returns: `array<T>`
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `non-increasing` <span class="semantics-info" title="The output contains no more elements than the visited input." aria-label="Cardinality definition: The output contains no more elements than the visited input.">i</span>
- Dependency: `per-element` <span class="semantics-info" title="An output element depends only on its corresponding visited input element." aria-label="Dependency definition: An output element depends only on its corresponding visited input element.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the array supplied as pipeline input to `compact` once in source order.



## Behavior

Equivalent to `filter(is-not-null)`. Keeps false, zero, empty text and nested values unchanged, including any nulls inside them. Reads only as far as the next non-null value requested.

**Kind:** Function  
**Scope:** `array`  
**Aliases:** None
{: .member-reference }
