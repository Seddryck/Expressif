---
layout: docs
title: "month-of-year"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 330
has_toc: false
permalink: /functions/temporal/month-of-year/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
month-of-year() → integer
```

returns a numeric value representing the month of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | month-of-year → 1
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-month-of-year`
{: .member-reference }
