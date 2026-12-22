---
layout: docs
title: "is-within-current-year"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 240
has_toc: false
permalink: /predicates/temporal/is-within-current-year/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-within-current-year() → boolean
```

Returns true if the date passed as argument is part of the same year than the current date. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-within-current-year → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `within-current-year`, `dateTime-is-within-current-year`
{: .member-reference }
