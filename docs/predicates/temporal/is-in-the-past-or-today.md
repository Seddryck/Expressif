---
layout: docs
title: "is-in-the-past-or-today"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 120
has_toc: false
permalink: /predicates/temporal/is-in-the-past-or-today/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-past-or-today() → boolean
```

Returns true if the date passed as argument is today or a date before. If a DateTime is passed as argument, it returns true if the date of this datetime is today or any other date before today. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-past-or-today → #true
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-past-or-today`, `dateTime-is-in-the-past-or-today`
{: .member-reference }
