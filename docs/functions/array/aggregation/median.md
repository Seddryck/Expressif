---
layout: docs
title: "median"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 150
has_toc: false
permalink: /functions/array/aggregation/median/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<nullable<numeric>> →
median() → nullable<numeric>
```

Returns the exact median of the accumulated numeric values.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
{1, 2, 9, 4} | fold(median) → 3
{1, 2} | scan(median) → {1, 1.5}
```
{% endraw %}


## Value shape

- Pipeline input: `array<nullable<numeric>>`
- Returns: `nullable<numeric>`





## Aggregation support

This function supports incremental aggregation and can be used with `fold`, `scan`, and `broadcast`.


## Argument evaluation

Visits each element of the array supplied to this median call in source order.



## Behavior

Null items are skipped. Empty and all-null inputs return null. Other items use the same numeric conversion as sum. Invalid conversions throw InvalidCastException. Two heaps retain one decimal per accepted item for exact ordering. Each addition takes O(log n) time and reading the middle takes O(1). For even counts the result is the midpoint of the two middle values, avoiding overflow even at decimal limits. Results use decimal precision and preserve fractional parts for integer inputs. Snapshot can be repeated between additions. Call CreateSession for a fresh, independent state.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** None
{: .member-reference }
