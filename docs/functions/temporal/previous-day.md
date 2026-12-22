---
layout: docs
title: "previous-day"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 380
has_toc: false
permalink: /functions/temporal/previous-day/
tags:
  - functions
  - temporal
generated: true
---

```
T →
previous-day() → T
```

Returns the dateTime that substract a day to the dateTime passed as argument value.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | previous-day → #"2024-01-14 12:30:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.






## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-previous-day`
{: .member-reference }
