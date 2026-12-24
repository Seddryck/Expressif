---
layout: docs
title: "is-weekday"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 200
has_toc: false
permalink: /predicates/temporal/is-weekday/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-weekday(
    weekday: weekday
) → boolean
```

Returns `true` if the date passed as the argument corresponds to the weekday passed as the parameter. Returns `false` otherwise.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `weekday` | `weekday` | Yes | The day of week to compare to the argument. |



## Examples

{% raw %}
```expressif
#"2024-01-15" | is-weekday("Monday") → #true
```
{% endraw %}




## Argument evaluation

- **`weekday`:** Evaluated once in the enclosing context.


## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `weekday`, `dateTime-is-weekday`
{: .member-reference }
