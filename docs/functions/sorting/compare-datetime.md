---
layout: docs
title: "compare-datetime"
parent: "Sorting functions"
grand_parent: "Functions library"
nav_order: 60
has_toc: false
permalink: /functions/sorting/compare-datetime/
tags:
  - functions
  - sorting
generated: true
---

```
date-time | datetimeoffset →
compare-datetime(
    right: date-time | datetimeoffset
) → ordering
```

Compares two values after datetime coercion and returns their relative ordering.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `right` | `date-time | datetimeoffset` | Yes | The value compared with the input value. |







## Behavior

Offset-bearing values compare by instant. Mixed offsetless and offset-bearing values return null. Offsetless values use datetime coercion.

**Kind:** Function  
**Scope:** `sorting`  
**Aliases:** None
{: .member-reference }
