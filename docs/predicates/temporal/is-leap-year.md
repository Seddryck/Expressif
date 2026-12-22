---
layout: docs
title: "is-leap-year"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 130
has_toc: false
permalink: /predicates/temporal/is-leap-year/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-leap-year() → boolean
```

Returns true if the year of the dateTime value passed as the argument is a leap year. If the argument is not a dateTime but a numeric, returns true if the integer part of this value corresponds to a year that is a leap year. Returns false otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-leap-year → #true
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `leap-year`, `dateTime-is-leap-year`
{: .member-reference }
