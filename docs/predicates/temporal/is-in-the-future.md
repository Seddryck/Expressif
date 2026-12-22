---
layout: docs
title: "is-in-the-future"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 70
has_toc: false
permalink: /predicates/temporal/is-in-the-future/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-future() → boolean
```

Returns true if the date passed as argument is after today. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-future → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-future`, `dateTime-is-in-the-future`
{: .member-reference }
