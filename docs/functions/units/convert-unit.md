---
layout: docs
title: "convert-unit"
parent: "Units functions"
grand_parent: "Functions library"
nav_order: 10
has_toc: false
permalink: /functions/units/convert-unit/
tags:
  - functions
  - units
generated: true
---

```
nullable<numeric> ΓåÆ
convert-unit(
    from: text,
    to: text
) ΓåÆ nullable<numeric>
```

Converts a numeric value between two UCUM units.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `from` | `text` | Yes | The UCUM code for the unit of the numeric pipeline input. |
| `to` | `text` | Yes | The UCUM code for the unit of the converted result. |



## Examples

{% raw %}
```expressif
1000 | convert-unit("m", "km") ΓåÆ 1
2 | convert-unit("m/s", "cm/s") ΓåÆ 200
```
{% endraw %}


## Value shape

- Pipeline input: `nullable<numeric>`
- Returns: `nullable<numeric>`





## Argument evaluation

- **`from`:** Evaluated once in the context enclosing this convert-unit call when the pipeline input is numeric.
- **`to`:** Evaluated once after from, in the same enclosing context, when the pipeline input is numeric.


## Behavior

Available after registering Expressif.Library.Units. Unit codes are case-sensitive and use the syntax supported by Firely Fhir.Metrics. Returns null for a null input, a missing or unsupported unit code, incompatible dimensions, or a result outside the decimal range.

**Kind:** Function  
**Scope:** `units`  
**Aliases:** None
{: .member-reference }
