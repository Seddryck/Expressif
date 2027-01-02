---
layout: docs
title: "asin"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 30
has_toc: false
permalink: /functions/numeric/trigonometry/asin/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
asin() → numeric
```

Returns the inverse sine of the input in radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
0.5 | asin | to-degrees ≈ 30
```
{% endraw %}






## Behavior

The result lies between −π/2 and π/2. Inputs outside [−1, 1] return `#null`. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
