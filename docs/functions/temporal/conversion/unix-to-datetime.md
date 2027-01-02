---
layout: docs
title: "unix-to-datetime"
parent: "Conversion functions"
grand_parent: "Temporal functions"
nav_order: 60
has_toc: false
permalink: /functions/temporal/conversion/unix-to-datetime/
tags:
  - functions
  - temporal/conversion
generated: true
---

```
numeric →
unix-to-datetime() → date-time
```

Converts seconds since 1970-01-01T00:00:00Z to a UTC date-time.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
-1 | unix-to-datetime → #"1969-12-31T23:59:59"
```
{% endraw %}






## Behavior

Negative values precede the epoch. Fractions smaller than 100 nanoseconds are truncated toward zero. Returns null for null or unsupported input and for values outside the inclusive range -62135596800 to 253402300799.9999999 seconds.

**Kind:** Function  
**Scope:** `temporal/conversion`  
**Aliases:** `unix-to-dateTime`
{: .member-reference }
