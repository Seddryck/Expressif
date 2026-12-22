---
layout: docs
title: "previous-business-days"
parent: "Calendar functions"
grand_parent: "Temporal functions"
nav_order: 130
has_toc: false
permalink: /functions/temporal/calendar/previous-business-days/
tags:
  - functions
  - temporal/calendar
generated: true
---

```
date-time | datetimeoffset →
previous-business-days(
    count: integer
) → date
```

Returns a new date value corresponding to the date passed as the argument, counting backward the business days (being weekdays different of Saturday and Sunday) specified as the parameter. It always returns a business day, as such if the date passed as the argument is a weekend, it considers that this date was the Friday before the argument value.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `count` | `integer` | Yes | The count of business days to move forward. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | previous-business-days(2) → #"2024-01-11"
```
{% endraw %}




## Argument evaluation

- **`count`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses its local date and clock components.

**Kind:** Function  
**Scope:** `temporal/calendar`  
**Aliases:** `temporal-to-previous-business-days`, `previous-business-day`, `subtract-business-days`
{: .member-reference }
