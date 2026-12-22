---
layout: docs
title: "day-of-month"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 120
has_toc: false
permalink: /functions/temporal/day-of-month/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
day-of-month() → integer
```

returns a numeric value representing the day of the month of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | day-of-month → 15
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-day-of-month`
{: .member-reference }
