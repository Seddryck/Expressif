---
layout: docs
title: "is-today"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 180
has_toc: false
permalink: /predicates/temporal/is-today/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-today() → boolean
```

Returns true if the date passed as argument is representing the current date. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-today → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `today`, `dateTime-is-today`
{: .member-reference }
