---
layout: docs
title: "is-in-the-past"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 100
has_toc: false
permalink: /predicates/temporal/is-in-the-past/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-past() → boolean
```

Returns true if the date passed as argument is before today. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-past → #true
```
{% endraw %}






## Behavior

Offset-bearing input is compared by instant.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-past`, `dateTime-is-in-the-past`
{: .member-reference }
