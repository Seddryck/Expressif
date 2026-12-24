---
layout: docs
title: "backward"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 20
has_toc: false
permalink: /functions/temporal/backward/
tags:
  - functions
  - temporal
generated: true
---

```
T →
backward(
    time: time,
    times: integer = 1
) → T
```

Returns a dateTime that subtract the timestamp passed as parameter to the argument. If times is specified this operation is reproduced.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `time` | `time` | Yes | The value to be subtracted to the argument value. |
| `times` | `integer` | No | An integer between 0 and +Infinity, indicating the number of times to repeat the subtraction Defaults to `1`. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | backward("01:30:00") → #"2024-01-15 11:00:00"
#"2024-01-15 12:30:00" | backward("01:30:00", 2) → #"2024-01-15 09:30:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

- **`time`:** Evaluated once in the enclosing context.
- **`times`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-backward`, `dateTime-to-subtract`
{: .member-reference }
