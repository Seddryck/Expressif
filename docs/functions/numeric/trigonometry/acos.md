---
layout: docs
title: "acos"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 10
has_toc: false
permalink: /functions/numeric/trigonometry/acos/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
acos() → numeric
```

Returns the inverse cosine of the input in radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
0.5 | acos ≈ 1.0471975511966
```
{% endraw %}






## Behavior

The result lies between 0 and π. Inputs outside [−1, 1] return `#null`. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
