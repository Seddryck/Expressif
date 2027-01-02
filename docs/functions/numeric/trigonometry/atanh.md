---
layout: docs
title: "atanh"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 70
has_toc: false
permalink: /functions/numeric/trigonometry/atanh/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
atanh() → numeric
```

Returns the inverse hyperbolic tangent of the input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
0.5 | atanh ≈ 0.54930614433405
```
{% endraw %}






## Behavior

Inputs outside the open interval (−1, 1) return `#null`. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
