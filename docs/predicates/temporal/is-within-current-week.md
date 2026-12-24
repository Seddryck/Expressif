---
layout: docs
title: "is-within-current-week"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 230
has_toc: false
permalink: /predicates/temporal/is-within-current-week/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-current-week() → boolean
```

Returns true if the date passed as argument is part of the same week than the current date. A week is starting on Monday and ending on Sunday. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-current-week → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-current-week`, `dateTime-is-within-current-week`
{: .member-reference }
