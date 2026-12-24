---
layout: docs
title: "invalid-to-date"
parent: "Conversion functions"
grand_parent: "Temporal functions"
nav_order: 30
has_toc: false
permalink: /functions/temporal/conversion/invalid-to-date/
tags:
  - functions
  - temporal/conversion
generated: true
---

```
T →
invalid-to-date(
    default: date-time
) → T
```

Returns the dateTime argument except if the value is not a valid dateTime then it returns the parameter value.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `default` | `date-time` | Yes | The dateTime to be returned if the argument is not a valid dateTime. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | invalid-to-date(#"2024-01-01 00:00:00") → #"2024-01-15 12:30:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`default`:** Evaluated once in the enclosing context only when the fallback value is needed.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal/conversion`  
**Aliases:** None
{: .member-reference }
