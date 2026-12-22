---
layout: docs
title: "change-of-minute"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 60
has_toc: false
permalink: /functions/temporal/change-of-minute/
tags:
  - functions
  - temporal
generated: true
---

```
T →
change-of-minute(
    minute: integer
) → T
```

returns a temporal value corresponding to the same instant of the argument value but with a new value for the second part.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `minute` | `integer` | Yes | The minute to set. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:45" | change-of-minute(15) → #"2024-01-15 12:15:45"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`minute`:** Evaluated once in the context surrounding this `change-of-minute` call.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-change-of-minute`
{: .member-reference }
