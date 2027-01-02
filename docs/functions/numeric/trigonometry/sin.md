---
layout: docs
title: "sin"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 100
has_toc: false
permalink: /functions/numeric/trigonometry/sin/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
sin() → numeric
```

Returns the sine of the input angle in radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
30 | to-radians | sin ≈ 0.5
```
{% endraw %}






## Behavior

Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
