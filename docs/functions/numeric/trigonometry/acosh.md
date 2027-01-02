---
layout: docs
title: "acosh"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 20
has_toc: false
permalink: /functions/numeric/trigonometry/acosh/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
acosh() → numeric
```

Returns the inverse hyperbolic cosine of the input.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
2 | acosh ≈ 1.3169578969248
```
{% endraw %}






## Behavior

Inputs below 1 return `#null`. Null input returns `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
