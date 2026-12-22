---
layout: docs
title: "is-within-upcoming-month"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 300
has_toc: false
permalink: /predicates/temporal/is-within-upcoming-month/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-upcoming-month() → boolean
```

Returns true if the date passed as argument is part of the month following than the current month. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-upcoming-month → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-upcoming-month`, `dateTime-is-within-upcoming-month`
{: .member-reference }
