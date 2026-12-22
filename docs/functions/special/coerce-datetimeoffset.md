---
layout: docs
title: "coerce-datetimeoffset"
parent: "Special functions"
grand_parent: "Functions library"
nav_order: 70
has_toc: false
permalink: /functions/special/coerce-datetimeoffset/
tags:
  - functions
  - special
generated: true
---

```
datetimeoffset | text →
coerce-datetimeoffset() → datetimeoffset
```

Attempts to convert text with an explicit UTC offset to a datetimeoffset value. Returns null when the input cannot be converted.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
"2026-07-15T10:00:00+02:00" | coerce-datetimeoffset → #"2026-07-15T10:00:00+02:00"
```
{% endraw %}






## Behavior

Preserves offset-bearing values and parses ISO 8601 text with Z or a signed UTC offset. Offsetless text and datetime values require an explicit offset assignment.

**Kind:** Function  
**Scope:** `special`  
**Aliases:** `special-to-coerce-datetime-offset`, `special-to-coerce-datetimeoffset`
{: .member-reference }
