---
layout: docs
title: "arctan-two"
parent: "Trigonometry functions"
grand_parent: "Numeric functions"
nav_order: 30
has_toc: false
permalink: /functions/numeric/trigonometry/arctan-two/
tags:
  - functions
  - numeric/trigonometry
generated: true
---

```
numeric →
arctan-two(
    x: numeric
) → numeric
```

Returns the angle in radians from the positive horizontal axis to the point (x, y).



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `x` | `numeric` | Yes | The horizontal coordinate of the point. |



## Examples

{% raw %}
```expressif
1 | arctan-two(-1) | to-degrees → 135
```
{% endraw %}




## Argument evaluation

- **`x`:** Evaluated once when the vertical coordinate is non-null and skipped otherwise. In `.y | arctan-two(.x)`, both fields come from the enclosing record.


## Behavior

The pipeline input is the vertical coordinate y. The result lies between −π and π, with π on the negative horizontal axis. The origin and a null coordinate return `#null`. For approximate results across runtimes, allow an absolute error of `1e-12 × max(1, |expected|)`.

**Kind:** Function  
**Scope:** `numeric/trigonometry`  
**Aliases:** None
{: .member-reference }
