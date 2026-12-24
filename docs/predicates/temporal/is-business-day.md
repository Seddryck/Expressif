---
layout: docs
title: "is-business-day"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 50
has_toc: false
permalink: /predicates/temporal/is-business-day/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-business-day() → boolean
```

Returns `true` if the date passed as the argument doesn't correspond to a Saturday or a Sunday. Returns `false` otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-business-day → #true
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `business-day`, `dateTime-is-business-day`
{: .member-reference }
