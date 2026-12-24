---
layout: docs
title: "is-within-current-month"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 220
has_toc: false
permalink: /predicates/temporal/is-within-current-month/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-current-month() → boolean
```

Returns true if the date passed as argument is part of the same month than the current date. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-current-month → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-current-month`, `dateTime-is-within-current-month`
{: .member-reference }
