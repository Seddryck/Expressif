---
layout: docs
title: "is-within-last-year"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 270
has_toc: false
permalink: /predicates/temporal/is-within-last-year/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-last-year() → boolean
```

Returns true if the date passed as argument is part of the year preceding the current year. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-last-year → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-last-year`, `dateTime-is-within-last-year`
{: .member-reference }
