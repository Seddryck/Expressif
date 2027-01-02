---
layout: docs
title: "first-match"
parent: "Selection functions"
grand_parent: "Array functions"
nav_order: 40
has_toc: false
permalink: /functions/array/selection/first-match/
tags:
  - functions
  - array/selection
generated: true
---

```
array<T> →
first-match(
    predicate: predicate
) → nullable<T>
```

Returns the first element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `predicate` | `predicate` | Yes | The condition an element must satisfy. |



## Examples

{% raw %}
```expressif
{1, 2, 3, 4} | first-match(greater-than(2)) → 3
```
{% endraw %}


## Value shape

- Pipeline input: `array<T>`
- Returns: `nullable<T>`
- `predicate`: Receives `T` and returns `boolean`.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.


## Structural semantics

- Cardinality: `collapsed` <span class="semantics-info" title="The visited collection produces one result." aria-label="Cardinality definition: The visited collection produces one result.">i</span>
- Dependency: `whole-input` <span class="semantics-info" title="An output depends on the complete visited input." aria-label="Dependency definition: An output depends on the complete visited input.">i</span>
- Ordering: `not-applicable` <span class="semantics-info" title="The result has no element ordering to describe." aria-label="Ordering definition: The result has no element ordering to describe.">i</span>

See [Structural semantics](/Expressif/language/structural-semantics/) for the definitions and their relationship to traversal and argument evaluation.


## Argument evaluation

Visits the array supplied as pipeline input to this `first-match` call in source order until the first match or the end.

- **`predicate`:** Evaluated once per visited element until true. A reference such as `.key` reads the current element’s key field.


## Behavior

Returns the original matching element immediately, even when it is null. Later elements are never read.

**Kind:** Function  
**Scope:** `array/selection`  
**Aliases:** None
{: .member-reference }
