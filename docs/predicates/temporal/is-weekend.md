---
layout: docs
title: "is-weekend"
parent: "Temporal predicates"
grand_parent: "Predicates library"
nav_order: 210
has_toc: false
permalink: /predicates/temporal/is-weekend/
tags:
  - predicates
  - temporal
generated: true
---

```
temporal →
is-weekend() → boolean
```

Returns `true` if the date passed as the argument corresponds to a Saturday or a Sunday. Returns `false` otherwise.



## Parameters



This predicate has no parameters.



## Examples

{% raw %}
```expressif
#"2024-01-15 12:30:00" | is-weekend → #false
```
{% endraw %}






## Behavior

Offset-bearing input uses local clock components for calendar predicates.

**Kind:** Predicate  
**Scope:** `temporal`  
**Aliases:** `weekend`, `dateTime-is-weekend`
{: .member-reference }
