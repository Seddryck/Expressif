---
layout: docs
title: "cosh"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 90
has_toc: false
permalink: /functions/numeric/trigonometry/cosh/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
cosh() → numeric
```

Returns the hyperbolic cosine of the input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | cosh ≈ 1.5430806348152
```
{% endraw %}






## Behavior

Null input returns `#null`. Results outside the decimal range return `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
