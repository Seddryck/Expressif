---
layout: docs
title: "is-within-previous-days"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 290
has_toc: false
permalink: /predicates/temporal/is-within-previous-days/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-previous-days(
    count: integer
) → boolean
```

Returns true if the date passed as argument is between the count of days before the current date and yesterday (both included). Returns false otherwise.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `count` | `integer` | Yes | Count of days to move backward. A value of 1 is equivalent to the predicate `yesterday` and a value of 0 will return false. |



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-previous-days(2) → #false
```
{% endraw %}




## Argument evaluation

- **`count`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-previous-days`, `dateTime-is-within-previous-days`
{: .member-reference }
