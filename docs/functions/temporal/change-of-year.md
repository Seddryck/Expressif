---
layout: docs
title: "change-of-year"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 90
has_toc: false
permalink: /functions/temporal/change-of-year/
tags:
  - functions
  - temporal
generated: true
---

```
T →
change-of-year(
    year: integer
) → T
```

returns a temporal value corresponding to the same day and month of the argument value but of the year passed as the parameter. If the original date was the 29th of February and the year passed as a parameter is not a leap year then it returns the 28th of February.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `year` | `integer` | Yes | The year to set. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:45" | change-of-year(2025) → #"2025-01-15 12:30:45"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`year`:** Evaluated once in the context surrounding this `change-of-year` call.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-change-of-year`
{: .member-reference }
