---
layout: docs
title: "last-of-year"
parent: "Calendar functions"
grand_parent: "Temporal functions"
nav_order: 70
has_toc: false
permalink: /functions/temporal/calendar/last-of-year/
tags:
  - functions
  - temporal/calendar
generated: true
---

```
T →
last-of-year() → T
```

Returns the 31st of December of the same year than the argument dateTime.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | last-of-year → #"2024-12-31 00:00:00"
```
{% endraw %}


## Value shape

- Pipeline input: `T`
- Returns: `T`

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.






## Behavior

Offset-bearing input uses local clock components and preserves its UTC offset in the result.

**Kind:** Function  
**Scope:** `temporal/calendar`  
**Aliases:** `dateTime-to-last-of-year`
{: .member-reference }
