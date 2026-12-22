---
layout: docs
title: "set-time"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 440
has_toc: false
permalink: /functions/temporal/set-time/
tags:
  - functions
  - temporal
generated: true
---

```
T →
set-time(
    instant: text
) → T
```

Returns a dateTime with the time part set to the value passed as parameter and the date part corresponding to the argument value.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `instant` | `text` | Yes | The time value to set as hours, minutes, seconds of the dateTime argument |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | set-time("01:30:00") → #"2024-01-15 01:30:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`instant`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-set-time`
{: .member-reference }
