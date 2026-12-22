---
layout: docs
title: "next-year"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 360
has_toc: false
permalink: /functions/temporal/next-year/
tags:
  - functions
  - temporal
generated: true
---

```
T →
next-year() → T
```

Returns the dateTime that adds a year to the dateTime passed as argument value.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | next-year → #"2025-01-15 12:30:00"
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
**Aliases:** `dateTime-to-next-year`
{: .member-reference }
