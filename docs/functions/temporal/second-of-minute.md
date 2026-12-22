---
layout: docs
title: "second-of-minute"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 430
has_toc: false
permalink: /functions/temporal/second-of-minute/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
second-of-minute() → integer
```

returns a numeric value representing the seconds of the minute of the date passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | second-of-minute → 0
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-second-of-minute`
{: .member-reference }
