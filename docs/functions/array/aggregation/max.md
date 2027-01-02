---
layout: docs
title: "max"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 140
has_toc: false
permalink: /functions/array/aggregation/max/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<union<numeric,datetimeoffset>> →
max() → nullable<union<numeric,datetimeoffset>>
```

Tracks the greatest numeric value or latest offset-bearing instant found during accumulation.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
{10, 30, 20} | fold(max) → 30
```
{% endraw %}


## Value shape

- Pipeline input: `array<union<numeric,datetimeoffset>>`
- Returns: `nullable<union<numeric,datetimeoffset>>`





## Aggregation support

This function supports incremental aggregation and can be used with `fold`, `scan`, and `broadcast`.




## Behavior

Offset-bearing items are ordered by instant and retain the selected original value. Mixed numeric and offset-bearing items are rejected.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** None
{: .member-reference }
