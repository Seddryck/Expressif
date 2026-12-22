---
layout: docs
title: "is-within-last-month"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 250
has_toc: false
permalink: /predicates/temporal/is-within-last-month/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-last-month() → boolean
```

Returns true if the date passed as argument is part of the month preceding than the current month. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-last-month → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-last-month`, `dateTime-is-within-last-month`
{: .member-reference }
