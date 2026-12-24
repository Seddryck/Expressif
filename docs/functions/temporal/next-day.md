---
layout: docs
title: "next-day"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 340
has_toc: false
permalink: /functions/temporal/next-day/
tags:
  - functions
  - temporal
generated: true
---

```
T →
next-day() → T
```

Returns the day immediately following the dateTime passed as argument value.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | next-day → #"2024-01-16 12:30:00"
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
**Aliases:** `dateTime-to-next-day`
{: .member-reference }
