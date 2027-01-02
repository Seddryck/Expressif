---
layout: docs
title: "substitute"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 110
has_toc: false
permalink: /functions/array/substitute/
tags:
  - functions
  - array
generated: true
---

```
array →
substitute(
    match: any,
    value: any
) → array
```

Replaces every element structurally equal to the match value with the same replacement. Returns `#null` for null or unsupported input.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `match` | `any` | Yes | The value to match by structural equality. |
| `value` | `any` | Yes | The replacement for every match. |



## Examples

{% raw %}
```expressif
{1, #null, 2, #null} | substitute(#null, 0) → {1, 0, 2, 0}
```
{% endraw %}


## Structural semantics

- Cardinality: `preserved` <span class="semantics-info" title="The output contains the same number of elements as the visited input." aria-label="Cardinality definition: The output contains the same number of elements as the visited input.">i</span>
- Dependency: `per-element` <span class="semantics-info" title="An output element depends only on its corresponding visited input element." aria-label="Dependency definition: An output element depends only on its corresponding visited input element.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits each element of the outer array supplied as pipeline input to `substitute` once in source order.

- **`match`:** Evaluated once in the context enclosing this `substitute` call. Field references read the surrounding record.
- **`value`:** Evaluated once in the context enclosing this `substitute` call. Field references read the surrounding record.


## Behavior

Both arguments accept `#null` and structured values. Compares whole elements without changing their contents and preserves length, order and unmatched elements. Compares and yields one element at a time as the result is consumed.

**Kind:** Function  
**Scope:** `array`  
**Aliases:** None
{: .member-reference }
