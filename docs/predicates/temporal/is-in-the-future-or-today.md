---
layout: docs
title: "is-in-the-future-or-today"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 90
has_toc: false
permalink: /predicates/temporal/is-in-the-future-or-today/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-future-or-today() → boolean
```

Returns true if the date passed as argument is today or a date after. If a DateTime is passed as argument, it must be today or after. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-future-or-today → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-future-or-today`, `dateTime-is-in-the-future-or-today`
{: .member-reference }
