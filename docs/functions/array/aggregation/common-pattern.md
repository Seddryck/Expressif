---
layout: docs
title: "common-pattern"
parent: "Aggregation functions"
grand_parent: "Array functions"
nav_order: 50
has_toc: false
permalink: /functions/array/aggregation/common-pattern/
tags:
  - functions
  - array/aggregation
generated: true
---

```
array<variadic-tuple<any>> →
common-pattern() → nullable<variadic-tuple<any>>
```

Returns a tuple that preserves positions equal across all input tuples and marks varying or missing positions with a wildcard.



## Parameters



This function has no parameters.



## Examples

{% raw %}
```expressif
{T(1, "A", #true), T(1, "B", #true)} | common-pattern → T(1, *, #true)
{T(1, #null, 3), T(1, #null)} | fold(common-pattern) → T(1, null, *)
```
{% endraw %}


## Value shape

- Pipeline input: `array<variadic-tuple<any>>`
- Returns: `nullable<variadic-tuple<any>>`





## Aggregation support

This function supports incremental aggregation and can be used with `fold`, `scan`, and `broadcast`.


## Argument evaluation

Visits each tuple in the array entering this call.



## Behavior

The result has the greatest input arity. Each position retains the first value when all tuples agree under tuple equality, including when all values are null. Otherwise it contains the wildcard `*`, distinct from null and the text `"*"`. An empty array returns null. A single tuple is returned unchanged. Empty tuples participate normally. Null and non-tuple elements throw InvalidCastException.

**Kind:** Function  
**Scope:** `array/aggregation`  
**Aliases:** None
{: .member-reference }
