---
layout: docs
title: "exp"
parent: "Arithmetic functions"
grand_parent: "Numeric functions"
nav_order: 70
has_toc: false
permalink: /functions/numeric/arithmetic/exp/
tags:
  - functions
  - numeric/arithmetic
generated: true
---

```
numeric →
exp() → numeric
```

Returns Euler’s number raised to the input power.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
1 | exp | round(12) → 2.718281828459
0 | exp → 1
```
{% endraw %}






## Behavior

Returns `#null` for null input or decimal overflow. Results are approximate and round to at most 28 decimal places. Values below 5 × 10⁻²⁹ round to zero.

**Kind:** Function  
**Scope:** `numeric/arithmetic`  
**Aliases:** None
{: .member-reference }
