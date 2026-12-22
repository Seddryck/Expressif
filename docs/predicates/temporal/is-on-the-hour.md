---
layout: docs
title: "is-on-the-hour"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 150
has_toc: false
permalink: /predicates/temporal/is-on-the-hour/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-on-the-hour() → boolean
```

Returns `true` if the argument is of type `DateTime` and the minutes, seconds and milliseconds are all set at `0`. Returns `false` otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-on-the-hour → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `on-the-hour`, `dateTime-is-on-the-hour`
{: .member-reference }
