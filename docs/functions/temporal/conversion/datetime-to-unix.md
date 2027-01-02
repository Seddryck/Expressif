---
layout: docs
title: "datetime-to-unix"
parent: "Conversion functions"
grand_parent: "Temporal functions"
nav_order: 20
has_toc: false
permalink: /functions/temporal/conversion/datetime-to-unix/
tags:
  - functions
  - temporal/conversion
generated: true
---

```
date-time | datetimeoffset →
datetime-to-unix() → numeric
```

Returns the elapsed seconds since 1970-01-01T00:00:00Z, including fractional seconds.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"1970-01-01T01:00:01+01:00" | datetime-to-unix → 1
```
{% endraw %}






## Behavior

Treats date-times without a kind or offset as UTC. Converts local date-times and offset-bearing values to UTC before counting seconds. Preserves 100-nanosecond precision, including before the epoch. All representable UTC date-times fit. Null, unsupported values and dates outside years 1 through 9999 return null.

**Kind:** Function  
**Scope:** `temporal/conversion`  
**Aliases:** `dateTime-to-unix`
{: .member-reference }
