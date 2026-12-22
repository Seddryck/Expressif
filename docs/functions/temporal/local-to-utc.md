---
layout: docs
title: "local-to-utc"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 280
has_toc: false
permalink: /functions/temporal/local-to-utc/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
local-to-utc(
    timeZoneLabel: text
) → datetimeoffset
```

Converts a datetime in the supplied time zone to UTC.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `timeZoneLabel` | `text` | Yes | The time-zone identifier or display-name label of the input value. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | local-to-utc("UTC") → #"2024-01-15T12:30:00+00:00"
```
{% endraw %}




## Argument evaluation

- **`timeZoneLabel`:** Evaluated once in the context surrounding this `local-to-utc` call.


## Behavior

An offset-bearing input must have the offset applicable to that instant in the supplied time zone. Invalid local times are rejected. An ambiguous offsetless local time is interpreted using the standard offset.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
