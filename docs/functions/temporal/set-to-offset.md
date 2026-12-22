---
layout: docs
title: "set-to-offset"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 460
has_toc: false
permalink: /functions/temporal/set-to-offset/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
set-to-offset(
    offset: text
) → datetimeoffset
```

Assigns a UTC offset while preserving the local date and clock time.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `offset` | `text` | Yes | The UTC offset in signed HH:mm format. |



## Examples

{% raw %}
```expressif
#"2026-07-15T10:00:00" | set-to-offset("+02:00") → #"2026-07-15T10:00:00+02:00"
```
{% endraw %}




## Argument evaluation

- **`offset`:** Evaluated once in the context surrounding this `set-to-offset` call.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
