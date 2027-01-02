---
layout: docs
title: "atan"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 50
has_toc: false
permalink: /functions/numeric/trigonometry/atan/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
atan() → numeric
```

Returns the inverse tangent of the input in radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | atan ≈ 0.78539816339745
```
{% endraw %}






## Behavior

The principal angle lies between −π/2 and π/2. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
