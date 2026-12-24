---
layout: docs
title: "change-of-second"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 80
has_toc: false
permalink: /functions/temporal/change-of-second/
tags:
  - functions
  - temporal
generated: true
---

```
T →
change-of-second(
    second: integer
) → T
```

returns a temporal value corresponding to the same instant of the argument value but with a new value for the second part.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `second` | `integer` | Yes | The second to set. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:45" | change-of-second(10) → #"2024-01-15 12:30:10"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`second`:** Evaluated once in the context surrounding this `change-of-second` call.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-change-of-second`
{: .member-reference }
