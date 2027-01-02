---
layout: docs
title: "fill"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 40
has_toc: false
permalink: /functions/array/fill/
tags:
  - functions
  - array
generated: true
---

```
array →
fill(
    value: any,
    start: integer = 0,
    length?: integer
) → array
```

Returns a new array with the selected positions replaced by the same value. Returns `#null` for negative bounds or null or unsupported input.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `value` | `any` | Yes | The replacement for every selected position. |
| `start` | `integer` | No | The zero-based first position to replace. Defaults to zero. |
| `length` | `integer` | No | The maximum number of positions to replace. Omit to fill through the end. Omission is preserved for operator-specific handling. |



## Examples

{% raw %}
```expressif
{1, 2, 3} | fill(0) → {0, 0, 0}
{1, 2, 3, 4} | fill(0, 2) → {1, 2, 0, 0}
{1, 2, 3, 4} | fill(0, 1, 2) → {1, 0, 0, 4}
```
{% endraw %}


## Structural semantics

- Cardinality: `preserved` <span class="semantics-info" title="The output contains the same number of elements as the visited input." aria-label="Cardinality definition: The output contains the same number of elements as the visited input.">i</span>
- Dependency: `per-element` <span class="semantics-info" title="An output element depends only on its corresponding visited input element." aria-label="Dependency definition: An output element depends only on its corresponding visited input element.">i</span>
- Ordering: `preserved` <span class="semantics-info" title="Relative source order is retained." aria-label="Ordering definition: Relative source order is retained.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Selects all positions of the array supplied as pipeline input to `fill` by default. With `start`, selects existing positions from that index through the end, limited to at most `length` positions when supplied.

- **`value`:** Evaluated once in the context enclosing this `fill` call. Field references read the surrounding record.
- **`start`:** When supplied, evaluated once in the context enclosing this `fill` call. Field references read the surrounding record.
- **`length`:** When supplied, evaluated once in the context enclosing this `fill` call. Field references read the surrounding record.


## Behavior

The array keeps its original length. A zero length or a start at or beyond the end leaves all elements unchanged. The replacement can be `#null` or a structured value. Yields one value per input element on demand, without copying the input.

**Kind:** Function  
**Scope:** `array`  
**Aliases:** None
{: .member-reference }
