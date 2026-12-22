---
layout: docs
title: "next-business-days"
parent: "Calendar functions"
grand_parent: "Temporal functions"
nav_order: 100
has_toc: false
permalink: /functions/temporal/calendar/next-business-days/
tags:
  - functions
  - temporal/calendar
generated: true
---

```
date-time | datetimeoffset →
next-business-days(
    count: integer
) → date
```

Returns a new date value corresponding to the date passed as the argument, counting forward the business days (being weekdays different of Saturday and Sunday) specified as the parameter. It always returns a business day, as such if the date passed as the argument is a weekend, it considers that this date was the Friday before the argument value.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `count` | `integer` | Yes | The count of business days to move forward. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | next-business-days(2) → #"2024-01-17"
```
{% endraw %}




## Argument evaluation

- **`count`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal/calendar`  
**Aliases:** `temporal-to-next-business-days`, `next-business-day`, `add-business-days`
{: .member-reference }
