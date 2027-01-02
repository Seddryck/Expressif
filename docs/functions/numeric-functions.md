---
layout: docs
title: "Numeric functions"
parent: "Functions library"

nav_order: 30
has_children: true
has_toc: false
permalink: /functions/numeric-functions/
tags:
  - functions
  - numeric

generated: true
---

Reference documentation for Expressif functions in the `numeric` scope.

| Name | Overview |
|:-----|:---------|
| [`absolute`]({{ '/functions/numeric/arithmetic/absolute/' | relative_url }}) | Returns the absolute value of the argument value. |
| [`acos`]({{ '/functions/numeric/trigonometry/acos/' | relative_url }}) | Returns the inverse cosine of the input in radians. |
| [`acosh`]({{ '/functions/numeric/trigonometry/acosh/' | relative_url }}) | Returns the inverse hyperbolic cosine of the input. |
| [`add`]({{ '/functions/numeric/arithmetic/add/' | relative_url }}) | Returns the sum of the input value and the parameter value. |
| [`arctan-two`]({{ '/functions/numeric/trigonometry/arctan-two/' | relative_url }}) | Returns the angle in radians from the positive horizontal axis to the point (x, y). |
| [`asin`]({{ '/functions/numeric/trigonometry/asin/' | relative_url }}) | Returns the inverse sine of the input in radians. |
| [`asinh`]({{ '/functions/numeric/trigonometry/asinh/' | relative_url }}) | Returns the inverse hyperbolic sine of the input. |
| [`atan`]({{ '/functions/numeric/trigonometry/atan/' | relative_url }}) | Returns the inverse tangent of the input in radians. |
| [`atanh`]({{ '/functions/numeric/trigonometry/atanh/' | relative_url }}) | Returns the inverse hyperbolic tangent of the input. |
| [`bucket`]({{ '/functions/numeric/classification/bucket/' | relative_url }}) | Classifies a numeric value into an equal-width bucket within a half-open interval. Returns `null` when the value is outside the interval or the bucket configuration is invalid. |
| [`bucket-with-outliers`]({{ '/functions/numeric/classification/bucket-with-outliers/' | relative_url }}) | Classifies a numeric value into an equal-width bucket, using additional buckets for values below and above the configured interval. Returns `null` when the bucket configuration is invalid. |
| [`ceiling`]({{ '/functions/numeric/rounding/ceiling/' | relative_url }}) | Returns the smallest integer greater than or equal to the argument number. |
| [`clip`]({{ '/functions/numeric/rounding/clip/' | relative_url }}) | Returns the value of an argument number, unless it is smaller than min, in which case it returns min, or greater than max, in which case it returns max. |
| [`cos`]({{ '/functions/numeric/trigonometry/cos/' | relative_url }}) | Returns the cosine of the input angle in radians. |
| [`cosh`]({{ '/functions/numeric/trigonometry/cosh/' | relative_url }}) | Returns the hyperbolic cosine of the input. |
| [`cube-power`]({{ '/functions/numeric/arithmetic/cube-power/' | relative_url }}) | Returns the the numeric argument value raised to the cube power. |
| [`cube-root`]({{ '/functions/numeric/arithmetic/cube-root/' | relative_url }}) | Returns cube root of the numeric argument value. |
| [`decrement`]({{ '/functions/numeric/arithmetic/decrement/' | relative_url }}) | Returns the argument number decremented of one unit. |
| [`divide`]({{ '/functions/numeric/arithmetic/divide/' | relative_url }}) | Returns the argument number divided by the parameter value. If the parameter value is `0`, it returns `null`. |
| [`floor`]({{ '/functions/numeric/rounding/floor/' | relative_url }}) | Returns the largest integer less than or equal to the argument number. |
| [`format-currency-prefix`]({{ '/functions/numeric/formatting/format-currency-prefix/' | relative_url }}) | Formats a numeric value as currency with the symbol before the number. Rounds midpoint values away from zero and returns null for null input or invalid formatting options. |
| [`format-currency-suffix`]({{ '/functions/numeric/formatting/format-currency-suffix/' | relative_url }}) | Formats a numeric value as currency with the symbol after the number. Rounds midpoint values away from zero and returns null for null input or invalid formatting options. |
| [`greatest-common-divisor`]({{ '/functions/numeric/arithmetic/greatest-common-divisor/' | relative_url }}) | Returns the greatest common divisor (GCD) of the argument integer and the parameter integer. Returns `null` if the argument is not an integer. |
| [`human-readable-format-binary-bytes`]({{ '/functions/numeric/formatting/human-readable-format-binary-bytes/' | relative_url }}) | Formats a numeric value as binary bytes using IEC prefixes. |
| [`human-readable-format-decimal`]({{ '/functions/numeric/formatting/human-readable-format-decimal/' | relative_url }}) | Formats a numeric value using decimal SI prefixes. |
| [`human-readable-format-decimal-bytes`]({{ '/functions/numeric/formatting/human-readable-format-decimal-bytes/' | relative_url }}) | Formats a numeric value as decimal bytes using SI prefixes. |
| [`increment`]({{ '/functions/numeric/arithmetic/increment/' | relative_url }}) | Returns the argument number incremented of one unit. |
| [`integer`]({{ '/functions/numeric/rounding/integer/' | relative_url }}) | Returns the value of an argument number rounded to the nearest integer. |
| [`invert`]({{ '/functions/numeric/arithmetic/invert/' | relative_url }}) | Returns the reciprocal of the argument number, meaning the result of the division of 1 by the argument number. If the argument value is `0`, it returns `null`. |
| [`lowest-common-multiple`]({{ '/functions/numeric/arithmetic/lowest-common-multiple/' | relative_url }}) | Returns the lowest common multiple (LCM) of the argument integer and the parameter integer. Returns `null` if the argument is not an integer. |
| [`multiply`]({{ '/functions/numeric/arithmetic/multiply/' | relative_url }}) | Returns the argument number multiplied by the parameter value. |
| [`nth-root`]({{ '/functions/numeric/arithmetic/nth-root/' | relative_url }}) | Returns the root specified by the parameter value of the numeric argument value. |
| [`null-to-zero`]({{ '/functions/numeric/conversion/null-to-zero/' | relative_url }}) | Returns the unmodified argument value except if the argument value is `null`, `empty` or `whitespace` then it returns `0`. |
| [`oppose`]({{ '/functions/numeric/arithmetic/oppose/' | relative_url }}) | Returns the integer being the additive inverse of the argument meaning that their sum is equal to zero. The opposite of 0 is 0. |
| [`percent-change`]({{ '/functions/numeric/arithmetic/percent-change/' | relative_url }}) | Returns the percentage change from the previous numeric value to the current input value. Returns `null` when the input or parameter cannot be evaluated or when the previous value is zero. |
| [`power`]({{ '/functions/numeric/arithmetic/power/' | relative_url }}) | Returns the the numeric argument value raised to the power specified by the parameter value. |
| [`round`]({{ '/functions/numeric/rounding/round/' | relative_url }}) | Returns the value of an argument number to the specified number of fractional digits. |
| [`sign`]({{ '/functions/numeric/arithmetic/sign/' | relative_url }}) | Returns an integer that indicates the sign of the argument value. It returns -1 if the value is strictly negative, 0 if the value is 0 and 1 if the value is strictly positive. |
| [`sin`]({{ '/functions/numeric/trigonometry/sin/' | relative_url }}) | Returns the sine of the input angle in radians. |
| [`sinh`]({{ '/functions/numeric/trigonometry/sinh/' | relative_url }}) | Returns the hyperbolic sine of the input. |
| [`square-power`]({{ '/functions/numeric/arithmetic/square-power/' | relative_url }}) | Returns the the numeric argument value raised to the square power. |
| [`square-root`]({{ '/functions/numeric/arithmetic/square-root/' | relative_url }}) | Returns square root of the numeric argument value. |
| [`subtract`]({{ '/functions/numeric/arithmetic/subtract/' | relative_url }}) | Returns the difference between the argument number and the parameter value. |
| [`tan`]({{ '/functions/numeric/trigonometry/tan/' | relative_url }}) | Returns the tangent of the input angle in radians. |
| [`tanh`]({{ '/functions/numeric/trigonometry/tanh/' | relative_url }}) | Returns the hyperbolic tangent of the input. |
| [`to-degrees`]({{ '/functions/numeric/trigonometry/to-degrees/' | relative_url }}) | Returns the input angle converted from radians to degrees. |
| [`to-radians`]({{ '/functions/numeric/trigonometry/to-radians/' | relative_url }}) | Returns the input angle converted from degrees to radians. |
