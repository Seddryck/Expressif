---
layout: docs
title: "ceiling-hour"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 30
has_toc: false
permalink: /functions/temporal/ceiling-hour/
tags:
  - functions
  - temporal
generated: true
---

```
T →
ceiling-hour() → T
```

Returns the dateTime passed as argument value with the minutes, seconds and milliseconds set to zero and an hour added.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | ceiling-hour → #"2024-01-15 13:00:00"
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
**Aliases:** `dateTime-to-ceiling-hour`
{: .member-reference }
