---
layout: docs
title: "is-in-the-future-or-now"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 80
has_toc: false
permalink: /predicates/temporal/is-in-the-future-or-now/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-in-the-future-or-now() → boolean
```

Returns true if the dateTime passed as argument is after now. If a Date is passed as argument, it returns true if the date is today or after. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-in-the-future-or-now → #false
```
{% endraw %}






## Behavior

Offset-bearing input is compared by instant.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `in-the-future-or-now`, `dateTime-is-in-the-future-or-now`
{: .member-reference }
