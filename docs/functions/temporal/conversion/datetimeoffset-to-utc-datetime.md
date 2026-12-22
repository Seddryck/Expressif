---
layout: docs
title: "datetimeoffset-to-utc-datetime"
parent: "Conversion functions"
grand_parent: "Temporal functions"
nav_order: 20
has_toc: false
permalink: /functions/temporal/conversion/datetimeoffset-to-utc-datetime/
tags:
  - functions
  - temporal/conversion
generated: true
---

```
datetimeoffset →
datetimeoffset-to-utc-datetime() → date-time
```

Returns the UTC date and clock time represented by an offset-bearing datetime, discarding the offset.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2026-07-15T10:00:00+02:00" | datetimeoffset-to-utc-datetime → #"2026-07-15T08:00:00"
```
{% endraw %}






## Behavior

Returns an offsetless datetime representing the UTC clock components. Returns null for a missing input.

**Kind:** Function  
**Scope:** `temporal/conversion`  
**Aliases:** None
{: .member-reference }
