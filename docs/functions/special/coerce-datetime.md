---
layout: docs
title: "coerce-datetime"
parent: "Special functions"
grand_parent: "Functions library"
nav_order: 60
has_toc: false
permalink: /functions/special/coerce-datetime/
tags:
  - functions
  - special
generated: true
---

```
date | date-time | datetimeoffset | text | year-month →
coerce-datetime() → date-time
```

Attempts to convert the input to a date-time value. Returns `null` when the input cannot be converted.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
"Hello World" | coerce-datetime → #null
```
{% endraw %}






## Behavior

Explicit conversion from datetimeoffset discards its offset and retains the represented local date and clock time. Use datetimeoffset-to-utc-datetime to retain the UTC clock time instead.

**Kind:** Function  
**Scope:** `special`  
**Aliases:** `special-to-coerce-datetime`
{: .member-reference }
