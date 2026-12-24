---
layout: docs
title: "duration-between"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 150
has_toc: false
permalink: /functions/temporal/duration-between/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
duration-between(
    previous: date | date-time | datetimeoffset | year-month
) → duration
```

Returns the signed duration between the current temporal value and a previous temporal value. Returns `null` when either value cannot be evaluated or the temporal values are incompatible.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `previous` | `date | date-time | datetimeoffset | year-month` | Yes | The previous temporal value to subtract from the current input. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | duration-between(#"2024-01-14 12:30:00") → #"2024-01-15 12:30:00" | duration-between(#"2024-01-14 12:30:00")
```
{% endraw %}




## Argument evaluation

- **`previous`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing operands are compared using their represented instants. Mixed offsetless and offset-bearing values return null.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
