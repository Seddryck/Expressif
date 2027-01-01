---
layout: docs
title: "Array functions"
parent: "Functions library"

nav_order: 10
has_children: true
has_toc: false
permalink: /functions/array-functions/
tags:
  - functions
  - array

generated: true
---

Reference documentation for Expressif functions in the `array` scope.

| Name | Overview |
|:-----|:---------|
| [`adjacent`]({{ '/functions/array/sequencing/adjacent/' | relative_url }}) | Evaluates an operation against every consecutive pair of input values. Returns `null` when the input cannot be evaluated. |
| [`any`]({{ '/functions/array/aggregation/any/' | relative_url }}) | Returns `true` when at least one accumulated boolean value is `true`. |
| [`array`]({{ '/functions/array/array/' | relative_url }}) | Constructs a new array by evaluating zero or more positional expressions from left to right against the same input. Spread arguments expand array values in place. This is the runtime-expression counterpart of array literal syntax. |
| [`assoc`]({{ '/functions/array/selection/assoc/' | relative_url }}) | Returns the first nonempty nested array whose first element structurally equals the key. Returns `#null` if no entry matches or the input is null or unsupported. |
| [`average`]({{ '/functions/array/aggregation/average/' | relative_url }}) | Returns the arithmetic mean of the accumulated numeric values. |
| [`broadcast`]({{ '/functions/array/aggregation/broadcast/' | relative_url }}) | Executes an accumulator once over the full input enumerable, then returns the final accumulated value repeated once for each input element. Returns `null` when the input is not an enumerable or is a string. |
| [`cardinality`]({{ '/functions/array/cardinality/' | relative_url }}) | Returns the number of elements in the input array. |
| [`chunk`]({{ '/functions/array/partitioning/chunk/' | relative_url }}) | Splits an array into consecutive, non-overlapping chunks of at most the specified size, preserving a final partial chunk. It resembles a count-based tumbling window but, unlike general sliding or hopping windows, has no separate step and always keeps the final partial chunk. It does not group items by inactivity or time. Returns `null` when the input cannot be evaluated. |
| [`chunk-around`]({{ '/functions/array/partitioning/chunk-around/' | relative_url }}) | Separates the element at a zero-based position from the elements before and after it, returning the three parts as a tuple. Returns `null` when the position is invalid or the input cannot be evaluated. |
| [`chunk-on`]({{ '/functions/array/partitioning/chunk-on/' | relative_url }}) | Splits an array on a zero-based boundary and returns the elements before and from that position as a tuple. Positions beyond the end use the end boundary. Returns `null` when the position is negative or the input cannot be evaluated. |
| [`chunk-while`]({{ '/functions/array/partitioning/chunk-while/' | relative_url }}) | Groups consecutive values while an operation over the complete current chunk and next candidate evaluates to `true`. Returns `null` when the operation does not produce a Boolean value or the input cannot be evaluated. |
| [`closest`]({{ '/functions/array/aggregation/closest/' | relative_url }}) | Returns the first non-null input value with the smallest absolute distance to the target. |
| [`closest-by`]({{ '/functions/array/selection/closest-by/' | relative_url }}) | Returns the original source element whose expression result is nearest to the numeric target. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`common-prefix`]({{ '/functions/array/aggregation/common-prefix/' | relative_url }}) | Returns the longest prefix shared by all accumulated strings. |
| [`common-suffix`]({{ '/functions/array/aggregation/common-suffix/' | relative_url }}) | Returns the longest suffix shared by all accumulated strings. |
| [`compact`]({{ '/functions/array/compact/' | relative_url }}) | Removes null elements while preserving the order and duplicates of the remaining elements. Returns `#null` for null or unsupported input. |
| [`complement`]({{ '/functions/array/set/complement/' | relative_url }}) | Returns the distinct values from the specified array that do not appear in the pipeline input, preserving the specified array order. Returns `null` when the input cannot be evaluated. |
| [`concat`]({{ '/functions/array/aggregation/concat/' | relative_url }}) | Combines accumulated text values in source order, inserting the separator only between values. |
| [`count`]({{ '/functions/array/aggregation/count/' | relative_url }}) | Counts the number of accumulated items, including `null` values. |
| [`difference`]({{ '/functions/array/set/difference/' | relative_url }}) | Returns the distinct values from the pipeline input that do not appear in the specified array, preserving the pipeline input order. Returns `null` when the input cannot be evaluated. |
| [`distinct`]({{ '/functions/array/set/distinct/' | relative_url }}) | Returns the unique values from the input array in the order of their first occurrence. Returns `null` when the input cannot be evaluated. |
| [`distribute-condition`]({{ '/functions/array/partitioning/distribute-condition/' | relative_url }}) | Distributes array values into matching and non-matching groups by evaluating a predicate once for each value. Returns `null` when the input cannot be evaluated. |
| [`distribute-random-split`]({{ '/functions/array/partitioning/distribute-random-split/' | relative_url }}) | Randomly distributes array values among output arrays according to relative output weights. Returns `null` when the input, weights, or seed cannot be evaluated. |
| [`distribute-round-robin`]({{ '/functions/array/partitioning/distribute-round-robin/' | relative_url }}) | Distributes successive array values cyclically among a requested number of output arrays. Returns `null` when the count is not strictly positive or the input cannot be evaluated. |
| [`distribute-weight`]({{ '/functions/array/partitioning/distribute-weight/' | relative_url }}) | Distributes array values into two groups whose aggregate evaluated weights are approximately balanced. Returns `null` when the input or a weight cannot be evaluated. |
| [`every`]({{ '/functions/array/aggregation/every/' | relative_url }}) | Returns `true` only when every accumulated boolean value is `true`. |
| [`fill`]({{ '/functions/array/fill/' | relative_url }}) | Returns a new array with the selected positions replaced by the same value. Returns `#null` for negative bounds or null or unsupported input. |
| [`filter`]({{ '/functions/array/filter/' | relative_url }}) | Applies a predicate expression to each input item and returns only items for which the predicate evaluates to `true`. Returns `null` when the input is not an enumerable or is a string. |
| [`first`]({{ '/functions/array/aggregation/first/' | relative_url }}) | Stores the first accumulated item and ignores all subsequent items. |
| [`first-elements`]({{ '/functions/array/selection/first-elements/' | relative_url }}) | Returns up to the requested number of elements from the start of the input enumerable. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`first-match`]({{ '/functions/array/selection/first-match/' | relative_url }}) | Returns the first element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input. |
| [`flat-map`]({{ '/functions/array/flat-map/' | relative_url }}) | Evaluates an array-producing expression for each input element and concatenates the resulting arrays in order. Flattens one level, preserving nested arrays and null elements. Empty arrays contribute no elements. Throws an argument error when an expression result is not an array, including null or text. |
| [`fold`]({{ '/functions/array/aggregation/fold/' | relative_url }}) | Executes an accumulator once over the full input enumerable and returns the final accumulated value. Returns `null` when the input is not an enumerable or is a string. |
| [`generate`]({{ '/functions/array/generate/' | relative_url }}) | Generates an array by repeatedly transforming a seed while a condition is satisfied. |
| [`group`]({{ '/functions/array/grouping/group/' | relative_url }}) | Groups pairs by structurally equal keys while preserving first-seen group and value order. |
| [`group-by`]({{ '/functions/array/grouping/group-by/' | relative_url }}) | Groups input values by keys calculated from one or more expressions. |
| [`intersection`]({{ '/functions/array/set/intersection/' | relative_url }}) | Returns the distinct values found in both the pipeline input and the specified array, preserving the pipeline input order. Returns `null` when the input cannot be evaluated. |
| [`join`]({{ '/functions/array/combination/join/' | relative_url }}) | Emits a pair for every matching left and right value, omitting left values without a match. Array right-hand values are grouped by key before lookup. |
| [`join-full`]({{ '/functions/array/combination/join-full/' | relative_url }}) | Emits every matching pair and preserves unmatched values from both sides with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null. |
| [`join-left`]({{ '/functions/array/combination/join-left/' | relative_url }}) | Emits every matching pair and preserves unmatched left values with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null. |
| [`join-right`]({{ '/functions/array/combination/join-right/' | relative_url }}) | Emits every matching pair and preserves unmatched right values with #null in the absent side. Array right-hand values are grouped by key before lookup. Null keys match null keys; composite keys use structural equality and duplicate values produce Cartesian combinations. Null or invalid collection inputs return null. |
| [`key`]({{ '/functions/array/grouping/key/' | relative_url }}) | Associates the input value with a key calculated by one or more expressions. |
| [`lag`]({{ '/functions/array/sequencing/lag/' | relative_url }}) | Returns the previous value for each input element. The first output value is `null` because there is no previous element. Preserves input cardinality (one output item per input item). Returns `null` when the input is not an enumerable or is a string. |
| [`last`]({{ '/functions/array/aggregation/last/' | relative_url }}) | Stores the most recently accumulated item. |
| [`last-elements`]({{ '/functions/array/selection/last-elements/' | relative_url }}) | Returns up to the requested number of elements from the end of the input enumerable, preserving their order. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`last-match`]({{ '/functions/array/selection/last-match/' | relative_url }}) | Returns the last element that satisfies the predicate. Returns `#null` if no element matches or for null or unsupported input. |
| [`lead`]({{ '/functions/array/sequencing/lead/' | relative_url }}) | Returns the next value for each input element. The last output value is `null` because there is no next element. Preserves input cardinality (one output item per input item). Returns `null` when the input is not an enumerable or is a string. |
| [`map`]({{ '/functions/array/map/' | relative_url }}) | Lazily applies a transformation to each requested input element in order. Each visited element produces one result. Returns `null` for unsupported input. |
| [`map-over`]({{ '/functions/array/map-over/' | relative_url }}) | Evaluates an expression once for every supplied value while preserving the pipeline input as the expression input. Tuple values are expanded into positional arguments for a bare callable. Returns `null` when values is not enumerable or is text. |
| [`map-with`]({{ '/functions/array/map-with/' | relative_url }}) | Evaluates an expression once for every supplied value, using that value as the pipeline input and the outer input as its argument. Tuple values remain ordinary pipeline values and are not expanded. Returns `null` when values is not enumerable or is text. |
| [`max`]({{ '/functions/array/aggregation/max/' | relative_url }}) | Tracks the greatest numeric value or latest offset-bearing instant found during accumulation. |
| [`max-by`]({{ '/functions/array/selection/max-by/' | relative_url }}) | Returns the original source element whose expression result is greatest. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`median`]({{ '/functions/array/aggregation/median/' | relative_url }}) | Returns the exact median of the accumulated numeric values. |
| [`min`]({{ '/functions/array/aggregation/min/' | relative_url }}) | Tracks the smallest numeric value or earliest offset-bearing instant found during accumulation. |
| [`min-by`]({{ '/functions/array/selection/min-by/' | relative_url }}) | Returns the original source element whose expression result is smallest. Preserves the first match on ties and skips null criteria. Returns `null` for empty arrays, all-null criteria, or non-array input. |
| [`only`]({{ '/functions/array/aggregation/only/' | relative_url }}) | Forwards only items satisfying the predicate to the wrapped accumulator. |
| [`pairwise`]({{ '/functions/array/sequencing/pairwise/' | relative_url }}) | Returns each consecutive pair of input values as a tuple. Returns `null` when the input cannot be evaluated. |
| [`pivot`]({{ '/functions/array/grouping/pivot/' | relative_url }}) | Groups values by row and column, applies a grouping summary, and reshapes the cells into records. |
| [`position-of`]({{ '/functions/array/sequencing/position-of/' | relative_url }}) | Returns the zero-based position of the first input item equal to the specified value. Returns `null` when no item matches or the input cannot be evaluated. |
| [`reduce`]({{ '/functions/array/aggregation/reduce/' | relative_url }}) | Combines array elements in source order by repeatedly evaluating an expression against the accumulated value and current element. |
| [`reverse`]({{ '/functions/array/sequencing/reverse/' | relative_url }}) | Returns the input enumerable with elements emitted in the opposite order. Preserves input cardinality (one output item per input item). Returns `null` when the input is not an enumerable or is a string. |
| [`scan`]({{ '/functions/array/aggregation/scan/' | relative_url }}) | Executes an accumulator progressively over the input enumerable and returns the intermediate accumulated value after each input element. Preserves input cardinality (one output item per input item). This differs from fold (final value only) and broadcast (final value repeated). Returns `null` when the input is not an enumerable or is a string. |
| [`single`]({{ '/functions/array/selection/single/' | relative_url }}) | Returns the only element of the input array without transforming it. Returns `null` when the input is empty, contains more than one element, or cannot be evaluated as an array. |
| [`single-match`]({{ '/functions/array/selection/single-match/' | relative_url }}) | Returns the only element that satisfies the predicate. Returns `#null` unless exactly one element matches or for null or unsupported input. |
| [`skip-first-elements`]({{ '/functions/array/selection/skip-first-elements/' | relative_url }}) | Omits the requested number of elements from the start of the input enumerable and returns the remainder. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`skip-last-elements`]({{ '/functions/array/selection/skip-last-elements/' | relative_url }}) | Omits the requested number of elements from the end of the input enumerable and returns the remainder. Returns `null` when the input is not an enumerable, is a string, or the count is negative. |
| [`slice-elements`]({{ '/functions/array/selection/slice-elements/' | relative_url }}) | Returns the elements in the zero-based half-open range from start, inclusive, to end, exclusive. Returns `null` when the input is not an enumerable, is a string, or either bound is negative. |
| [`substitute`]({{ '/functions/array/substitute/' | relative_url }}) | Replaces every element structurally equal to the match value with the same replacement. Returns `#null` for null or unsupported input. |
| [`sum`]({{ '/functions/array/aggregation/sum/' | relative_url }}) | Computes the sum of all accumulated numeric values. |
| [`symmetric-difference`]({{ '/functions/array/set/symmetric-difference/' | relative_url }}) | Returns the distinct values that appear in exactly one of the two arrays, listing pipeline-input exclusives first and parameter-array exclusives second while preserving order within each source. Returns `null` when the input cannot be evaluated. |
| [`to-tuple`]({{ '/functions/array/to-tuple/' | relative_url }}) | Returns a tuple containing the input array's elements in order. Returns `null` when the input is not an array. |
| [`union`]({{ '/functions/array/set/union/' | relative_url }}) | Returns the distinct values appearing in either the pipeline input or the specified array, listing pipeline-input values first and argument-only values second while preserving order within each source. Returns `null` when the input cannot be evaluated. |
| [`unpivot`]({{ '/functions/array/grouping/unpivot/' | relative_url }}) | Converts selected present record fields into rows, preserving retained fields and source order. |
| [`value-at`]({{ '/functions/array/selection/value-at/' | relative_url }}) | Returns the input item at the specified zero-based position. Returns `null` when the position is negative or out of range, or the input cannot be evaluated. |
| [`with-position`]({{ '/functions/array/sequencing/with-position/' | relative_url }}) | Returns each input item paired with its zero-based position as a tuple in `(position, value)` order. Preserves input order and cardinality. Position terminology distinguishes sequence locations from indexes used to accelerate searches. Returns `null` when the input cannot be evaluated. |
| [`zip`]({{ '/functions/array/combination/zip/' | relative_url }}) | Combines corresponding values from the input array and a second array into two-element tuples, stopping when either array is exhausted. Returns `null` when either value cannot be evaluated as an array. |
| [`zip-cycle`]({{ '/functions/array/combination/zip-cycle/' | relative_url }}) | Combines values from two arrays into two-element tuples until the longer array is exhausted, cycling each non-empty shorter array from its beginning. Returns an empty array when both inputs are empty and `null` when exactly one input is empty or either value cannot be evaluated as an array. |
| [`zip-padded`]({{ '/functions/array/combination/zip-padded/' | relative_url }}) | Combines corresponding values from the input array and a second array into two-element tuples until both arrays are exhausted, using `null` for a missing value. Returns `null` when either value cannot be evaluated as an array. |
| [`zip-strict`]({{ '/functions/array/combination/zip-strict/' | relative_url }}) | Combines corresponding values from equally sized input and parameter arrays into two-element tuples. Returns `null` when the arrays have different lengths or either value cannot be evaluated as an array. |
