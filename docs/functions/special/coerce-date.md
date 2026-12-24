---
layout: docs
title: "coerce-date"
parent: "Special functions"
grand_parent: "Functions library"
nav_order: 50
has_toc: false
permalink: /functions/special/coerce-date/
tags:
  - functions
  - special
generated: true
---

```
date | date-time | datetimeoffset | text | year-month →
coerce-date() → date
```

Attempts to convert the input to a date value. Returns `null` when the input cannot be converted.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
"Hello World" | coerce-date → #null
```
{% endraw %}






## Behavior

Offset-bearing input uses the represented local date and clock components.

**Kind:** Function  
**Scope:** `special`  
**Aliases:** `special-to-coerce-date`
{: .member-reference }
