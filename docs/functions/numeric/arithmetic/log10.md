---
layout: docs
title: "log10"
parent: "Arithmetic functions"
grand_parent: "Numeric functions"
nav_order: 130
has_toc: false
permalink: /functions/numeric/arithmetic/log10/
tags:
  - functions
  - numeric/arithmetic
generated: true
---

```
numeric →
log10() → numeric
```

Returns the base-10 logarithm of the input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
100 | log10 → 2
```
{% endraw %}






## Behavior

Returns `#null` for null, zero, or negative input. Results are approximate.

**Kind:** Function  
**Scope:** `numeric/arithmetic`  
**Aliases:** `log-x`
{: .member-reference }
