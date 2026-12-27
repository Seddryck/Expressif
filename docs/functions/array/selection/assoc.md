---
layout: docs
title: "assoc"
parent: "Selection functions"
grand_parent: "Array functions"
nav_order: 10
has_toc: false
permalink: /functions/array/selection/assoc/
tags:
  - functions
  - array/selection
generated: true
---

```
array →
assoc(
    key: any
) → array
```

Returns the first nonempty nested array whose first element structurally equals the key. Returns `#null` if no entry matches or the input is null or unsupported.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `key` | `any` | Yes | The value to look up. |



## Examples

{% raw %}
```expressif
{{"a", 1}, {"b", 2, 3}} | assoc("b") → {"b", 2, 3}
```
{% endraw %}


## Structural semantics

- Cardinality: `collapsed` <span class="semantics-info" title="The visited collection produces one result." aria-label="Cardinality definition: The visited collection produces one result.">i</span>
- Dependency: `whole-input` <span class="semantics-info" title="An output depends on the complete visited input." aria-label="Dependency definition: An output depends on the complete visited input.">i</span>
- Ordering: `not-applicable` <span class="semantics-info" title="The result has no element ordering to describe." aria-label="Ordering definition: The result has no element ordering to describe.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits elements of the outer array supplied as pipeline input to `assoc` in source order, stopping at the first match.

- **`key`:** Evaluated once in the context enclosing this `assoc` call. Field references read the surrounding record.


## Behavior

Skips empty arrays and non-array elements. A `#null` key matches a `#null` first element. The result includes every element of the matching entry.

**Kind:** Function  
**Scope:** `array/selection`  
**Aliases:** None
{: .member-reference }
