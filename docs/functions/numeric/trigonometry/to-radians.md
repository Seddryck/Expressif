---
layout: docs
title: "to-radians"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 150
has_toc: false
permalink: /functions/numeric/trigonometry/to-radians/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
to-radians() → numeric
```

Returns the input angle converted from degrees to radians.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
180 | to-radians ≈ 3.1415926535898
```
{% endraw %}






## Behavior

Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
