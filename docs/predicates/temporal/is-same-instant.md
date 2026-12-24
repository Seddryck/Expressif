---
layout: docs
title: "is-same-instant"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 170
has_toc: false
permalink: /predicates/temporal/is-same-instant/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-same-instant(
    reference: date-time | datetimeoffset
) → boolean
```

Returns true if the temporal value passed as argument is equal to the temporal value passed as parameter.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `reference` | `date-time | datetimeoffset` | Yes | A temporal value to compare to the argument. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-same-instant(#"2024-01-14 12:30:00") → #false
```
{% endraw %}




## Argument evaluation

- **`reference`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing values compare by instant. Mixed offsetless and offset-bearing comparisons return false.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `same-instant`, `dateTime-is-same-instant`
{: .member-reference }
