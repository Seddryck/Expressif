---
layout: docs
title: "second-of-hour"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 420
has_toc: false
permalink: /functions/temporal/second-of-hour/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
second-of-hour() → integer
```

returns a numeric value representing the seconds of the hour of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | second-of-hour → 1800
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-second-of-hour`
{: .member-reference }
