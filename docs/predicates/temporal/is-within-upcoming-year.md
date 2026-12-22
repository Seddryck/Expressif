---
layout: docs
title: "is-within-upcoming-year"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 320
has_toc: false
permalink: /predicates/temporal/is-within-upcoming-year/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-upcoming-year() → boolean
```

Returns true if the date passed as argument is part of the year following the current year. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-upcoming-year → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-upcoming-year`, `dateTime-is-within-upcoming-year`
{: .member-reference }
