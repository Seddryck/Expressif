---
layout: docs
title: "set-to-utc"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 470
has_toc: false
permalink: /functions/temporal/set-to-utc/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
set-to-utc() → datetimeoffset
```

Assigns UTC while preserving the local date and clock time.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | set-to-utc → #"2024-01-15T12:30:00+00:00"
```
{% endraw %}





**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
