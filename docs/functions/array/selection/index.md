---
layout: docs
title: "Selection functions"
parent: "Array functions"
grand_parent: "Functions library"
nav_order: 50
has_children: true
has_toc: false
permalink: /functions/array/selection/
tags:
  - functions
  - array
  - selection
generated: true
---

Reference documentation for Expressif functions in the `array/selection` scope.

| Name | Overview |
|:-----|:---------|
| [`assoc`]({{ '/functions/array/selection/assoc/' | relative_url }}) | Returns the first nonempty nested array whose first element structurally equals the key. Returns `#null` if no entry matches or the input is null or unsupported. |
| [`closest-by`]({{ '/functions/array/selection/closest-by/' | relative_url }}) | Returns the original source element whose expression result is nearest to the numeric target. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`first-elements`]({{ '/functions/array/selection/first-elements/' | relative_url }}) | Returns up to the requested number of elements from the start of the input enumerable. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`first-match`]({{ '/functions/array/selection/first-match/' | relative_url }}) | Returns the first element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input. |
| [`last-elements`]({{ '/functions/array/selection/last-elements/' | relative_url }}) | Returns up to the requested number of elements from the end of the input enumerable, preserving their order. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`last-match`]({{ '/functions/array/selection/last-match/' | relative_url }}) | Returns the last element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input. |
| [`max-by`]({{ '/functions/array/selection/max-by/' | relative_url }}) | Returns the original source element whose expression result is greatest. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`min-by`]({{ '/functions/array/selection/min-by/' | relative_url }}) | Returns the original source element whose expression result is smallest. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`single`]({{ '/functions/array/selection/single/' | relative_url }}) | Returns the only element of the input array without transforming it. Returns `null` when the input is empty, contains more than one element, or cannot be evaluated as an array. |
| [`single-match`]({{ '/functions/array/selection/single-match/' | relative_url }}) | Returns the only element that satisfies the predicate. Returns `#null` unless exactly one element matches or for null or unsupported input. |
| [`skip-first-elements`]({{ '/functions/array/selection/skip-first-elements/' | relative_url }}) | Omits the requested number of elements from the start of the input enumerable and returns the remainder. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`skip-last-elements`]({{ '/functions/array/selection/skip-last-elements/' | relative_url }}) | Omits the requested number of elements from the end of the input enumerable and returns the remainder. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`slice-elements`]({{ '/functions/array/selection/slice-elements/' | relative_url }}) | Returns the elements in the zero-based half-open range from start, inclusive, to end, exclusive. Returns `null` when the input is not an enumerable, is a string, or either bound is negative. |
| [`value-at`]({{ '/functions/array/selection/value-at/' | relative_url }}) | Returns the input item at the specified zero-based position. Returns `null` when the position is negative or out of range, or the input cannot be evaluated. |
