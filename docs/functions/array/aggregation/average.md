---
layout: docs
title: "average"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 20
has_toc: false
permalink: /functions/array/aggregation/average/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<nullable<numeric>> →
average() → nullable<numeric>
```

Returns the arithmetic mean of the accumulated numeric values.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
{1, 2, 9, 4} | fold(average) → 4
{1, 2} | scan(average) → {1, 1.5}
```
{% endraw %}


## Value shape

- Pipeline input: `array<nullable<numeric>>`
- Returns: `nullable<numeric>`





## Aggregation support

This function supports incremental aggregation and can be used with `fold`, `scan`, and `broadcast`.


## Argument evaluation

Visits each element of the array supplied to this average call in source order.



## Behavior

Null items are skipped. Empty and all-null inputs return null. Other items use the same numeric conversion as sum. Invalid conversions throw InvalidCastException. Each session stores only a decimal sum and a 64-bit count. If either overflows, Add throws OverflowException without changing the session. Decimal addition can round, so input order can affect the result. Results use decimal precision and preserve fractional parts for integer inputs. Snapshot can be repeated between additions. Call CreateSession for a fresh, independent state.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** None
{: .member-reference }
