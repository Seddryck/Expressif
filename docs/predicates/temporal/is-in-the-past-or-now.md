---
layout: docs
title: "is-in-the-past-or-now"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 110
has_toc: false
permalink: /predicates/temporal/is-in-the-past-or-now/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-past-or-now() → boolean
```

Returns true if the dateTime passed as argument is before now. If a Date is passed as argument, it returns true if the date is today or before. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-past-or-now → #true
```
{% endraw %}






## Behavior

Offset-bearing input is compared by instant.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-past-or-now`, `dateTime-is-in-the-past-or-now`
{: .member-reference }
