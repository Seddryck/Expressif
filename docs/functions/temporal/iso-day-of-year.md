---
layout: docs
title: "iso-day-of-year"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 230
has_toc: false
permalink: /functions/temporal/iso-day-of-year/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
iso-day-of-year() → integer
```

returns a numeric value representing the day position within the year of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | iso-day-of-year → 15
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-iso-day-of-year`
{: .member-reference }
