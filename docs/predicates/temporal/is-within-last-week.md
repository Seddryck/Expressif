---
layout: docs
title: "is-within-last-week"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 260
has_toc: false
permalink: /predicates/temporal/is-within-last-week/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-last-week() → boolean
```

Returns true if the date passed as argument is part of the week preceding the current week. A week is starting on Monday and ending on Sunday. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-last-week → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-last-week`, `dateTime-is-within-last-week`
{: .member-reference }
