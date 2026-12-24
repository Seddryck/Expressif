---
layout: docs
title: "hour-minute-second"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 210
has_toc: false
permalink: /functions/temporal/hour-minute-second/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
hour-minute-second() → text
```

returns a textual value at format hh:mm:ss (24 hours format) representing the hours, minutes, and seconds of the dateTime passed as the argument



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | hour-minute-second → "12:30:00"
```
{% endraw %}






## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** `dateTime-to-hour-minute-second`
{: .member-reference }
