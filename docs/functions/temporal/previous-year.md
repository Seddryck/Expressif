---
layout: docs
title: "previous-year"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 400
has_toc: false
permalink: /functions/temporal/previous-year/
tags:
  - functions
  - temporal
generated: true
---

```
T →
previous-year() → T
```

Returns the dateTime that substract a year to the dateTime passed as argument value.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | previous-year → #"2023-01-15 12:30:00"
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
**Aliases:** `dateTime-to-previous-year`
{: .member-reference }
