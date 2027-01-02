---
layout: docs
title: "tan"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 120
has_toc: false
permalink: /functions/numeric/trigonometry/tan/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
tan() → numeric
```

Returns the tangent of the input angle in radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | tan ≈ 1.5574077246549
```
{% endraw %}






## Behavior

Returns `#null` when the absolute cosine is at most 1e-14, including odd multiples of π/2 within that tolerance. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
