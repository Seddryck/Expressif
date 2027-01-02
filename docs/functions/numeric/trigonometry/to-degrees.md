---
layout: docs
title: "to-degrees"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 140
has_toc: false
permalink: /functions/numeric/trigonometry/to-degrees/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
to-degrees() → numeric
```

Returns the input angle converted from radians to degrees.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | to-degrees ≈ 57.295779513082
```
{% endraw %}






## Behavior

Null input returns `#null`. Results outside the decimal range return `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
