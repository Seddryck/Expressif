---
layout: docs
title: "is-within-next-days"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 280
has_toc: false
permalink: /predicates/temporal/is-within-next-days/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-next-days(
    count: integer
) → boolean
```

Returns true if the date passed as argument is between tomorrow and the count of days after the current date. Returns false otherwise.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `count` | `integer` | Yes | Count of days to move forward. A value of 1 is equivalent to the predicate `tomorrow` and a value of 0 will return false. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-next-days(2) → #false
```
{% endraw %}




## Argument evaluation

- **`count`:** Evaluated once in the enclosing context only when the date passes the lower-bound check.


## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-next-days`, `dateTime-is-within-next-days`
{: .member-reference }
