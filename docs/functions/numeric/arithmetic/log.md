---
layout: docs
title: "log"
parent: "Arithmetic functions"
grand_parent: "Numeric functions"
nav_order: 120
has_toc: false
permalink: /functions/numeric/arithmetic/log/
tags:
  - functions
  - numeric/arithmetic
generated: true
---

```
numeric →
log(
    base: numeric
) → numeric
```

Returns the logarithm of the input in the specified base.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `base` | `numeric` | Yes | The base of the logarithm. |



## Examples

{% raw %}
```expressif
8 | log(2) → 3
8 | log(0.5) → -3
```
{% endraw %}




## Argument evaluation

- **`base`:** Evaluated once for positive input and skipped otherwise. In `.value | log(.radix)`, `.radix` reads the same enclosing record as `.value`.


## Behavior

Omitting the base causes a binding error. Returns `#null` for null or nonpositive input, a null or nonpositive base, a base of one, or decimal overflow. Bases between zero and one are valid. Results are approximate.

**Kind:** Function  
**Scope:** `numeric/arithmetic`  
**Aliases:** None
{: .member-reference }
