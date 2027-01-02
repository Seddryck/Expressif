---
layout: docs
title: "sinh"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 110
has_toc: false
permalink: /functions/numeric/trigonometry/sinh/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
sinh() → numeric
```

Returns the hyperbolic sine of the input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | sinh ≈ 1.1752011936438
```
{% endraw %}






## Behavior

Null input returns `#null`. Results outside the decimal range return `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
