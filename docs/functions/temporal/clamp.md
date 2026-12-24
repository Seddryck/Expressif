---
layout: docs
title: "clamp"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 110
has_toc: false
permalink: /functions/temporal/clamp/
tags:
  - functions
  - temporal
generated: true
---

```
T →
clamp(
    min: date-time | datetimeoffset,
    max: date-time | datetimeoffset
) → T
```

Returns the value of an argument dateTime, unless it is before min (in which case it returns min), or after max (in which case it returns max).



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `min` | `date-time | datetimeoffset` | Yes | value returned in case the argument value is before than it |
| `max` | `date-time | datetimeoffset` | Yes | value returned in case the argument value is after than it |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | clamp(#"2024-01-01 00:00:00", #"2024-01-31 00:00:00") → #"2024-01-15 12:30:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`min`:** For offsetless input, evaluated in the enclosing context to check the lower bound and again if returned. For offset-bearing input, evaluated once.
- **`max`:** For offsetless input, evaluated when the lower-bound check allows it, then again if returned. For offset-bearing input, evaluated once when the lower bound is compatible.


## Behavior

Offset-bearing bounds must both carry explicit offsets. Bounds are compared by instant and the result retains the input offset. Mixed offsetless and offset-bearing values return null.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-clamp`, `dateTime-to-clip`
{: .member-reference }
