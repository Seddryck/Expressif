---
layout: docs
title: "to-offset"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 480
has_toc: false
permalink: /functions/temporal/to-offset/
tags:
  - functions
  - temporal
generated: true
---

```
datetimeoffset →
to-offset(
    offset: text
) → datetimeoffset
```

Converts an offset-bearing datetime to the specified UTC offset while preserving the instant.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `offset` | `text` | Yes | The UTC offset in signed HH:mm format. |



## Examples

{% raw %}
```expressif
#"2026-07-15T10:00:00+02:00" | to-offset("+00:00") → #"2026-07-15T08:00:00+00:00"
```
{% endraw %}




## Argument evaluation

- **`offset`:** Evaluated once in the context surrounding this `to-offset` call.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
