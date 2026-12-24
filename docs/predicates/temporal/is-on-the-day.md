---
layout: docs
title: "is-on-the-day"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 140
has_toc: false
permalink: /predicates/temporal/is-on-the-day/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-on-the-day() → boolean
```

Returns `true` if the argument is of type `DateOnly` or of type `DateTime` but the Time part is set at exactly midnight. Returns `false` otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-on-the-day → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `on-the-day`, `dateTime-is-on-the-day`
{: .member-reference }
