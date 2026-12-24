---
layout: docs
title: "year-of-era"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 510
has_toc: false
permalink: /functions/temporal/year-of-era/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
year-of-era() → integer
```

returns a numeric value representing the year of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | year-of-era → 2024
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-year-of-era`
{: .member-reference }
