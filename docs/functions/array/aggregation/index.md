---
layout: docs
title: "Aggregation functions"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 10
has_children: true
has_toc: false
permalink: /functions/array/aggregation/
tags:
  - functions
  - array
  - aggregation
generated: true
---

Reference documentation for Expressif functions in the `array/aggregation` scope.

| Name | Overview |
|:-----|:---------|
| [`any`]({{ '/functions/array/aggregation/any/' | relative_url }}) | Returns `true` when at least one accumulated boolean value is `true`. |
| [`average`]({{ '/functions/array/aggregation/average/' | relative_url }}) | Returns the arithmetic mean of the accumulated numeric values. |
| [`broadcast`]({{ '/functions/array/aggregation/broadcast/' | relative_url }}) | Executes an accumulator once over the full input enumerable, then returns the final accumulated value repeated once for each input element. Returns `null` when the input is not an enumerable or is a string. |
| [`closest`]({{ '/functions/array/aggregation/closest/' | relative_url }}) | Returns the first non-null input value with the smallest absolute distance to the target. |
| [`common-pattern`]({{ '/functions/array/aggregation/common-pattern/' | relative_url }}) | Returns a tuple that preserves positions equal across all input tuples and marks varying or missing positions with a wildcard. |
| [`common-prefix`]({{ '/functions/array/aggregation/common-prefix/' | relative_url }}) | Returns the longest prefix shared by all accumulated strings. |
| [`common-suffix`]({{ '/functions/array/aggregation/common-suffix/' | relative_url }}) | Returns the longest suffix shared by all accumulated strings. |
| [`concat`]({{ '/functions/array/aggregation/concat/' | relative_url }}) | Combines accumulated text values in source order, inserting the separator only between values. |
| [`count`]({{ '/functions/array/aggregation/count/' | relative_url }}) | Counts the number of accumulated items, including `null` values. |
| [`every`]({{ '/functions/array/aggregation/every/' | relative_url }}) | Returns `true` only when every accumulated boolean value is `true`. |
| [`first`]({{ '/functions/array/aggregation/first/' | relative_url }}) | Stores the first accumulated item and ignores all subsequent items. |
| [`fold`]({{ '/functions/array/aggregation/fold/' | relative_url }}) | Executes an accumulator once over the full input enumerable and returns the final accumulated value. Returns `null` when the input is not an enumerable or is a string. |
| [`last`]({{ '/functions/array/aggregation/last/' | relative_url }}) | Stores the most recently accumulated item. |
| [`max`]({{ '/functions/array/aggregation/max/' | relative_url }}) | Tracks the greatest numeric value or latest offset-bearing instant found during accumulation. |
| [`median`]({{ '/functions/array/aggregation/median/' | relative_url }}) | Returns the exact median of the accumulated numeric values. |
| [`min`]({{ '/functions/array/aggregation/min/' | relative_url }}) | Tracks the smallest numeric value or earliest offset-bearing instant found during accumulation. |
| [`only`]({{ '/functions/array/aggregation/only/' | relative_url }}) | Forwards only items satisfying the predicate to the wrapped accumulator. |
| [`reduce`]({{ '/functions/array/aggregation/reduce/' | relative_url }}) | Combines array elements in source order by repeatedly evaluating an expression against the accumulated value and current element. |
| [`rolling`]({{ '/functions/array/aggregation/rolling/' | relative_url }}) | Folds each trailing frame independently and returns one result per input element in source order. Each frame ends at the current element and uses the available prefix until it reaches the requested size. |
| [`scan`]({{ '/functions/array/aggregation/scan/' | relative_url }}) | Executes an accumulator progressively over the input enumerable and returns the intermediate accumulated value after each input element. Preserves input cardinality (one output item per input item). This differs from fold (final value only) and broadcast (final value repeated). Returns `null` when the input is not an enumerable or is a string. |
| [`sum`]({{ '/functions/array/aggregation/sum/' | relative_url }}) | Computes the sum of all accumulated numeric values. |
