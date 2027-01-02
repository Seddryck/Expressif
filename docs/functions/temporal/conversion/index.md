---
layout: docs
title: "Conversion functions"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 10
has_children: true
has_toc: false
permalink: /functions/temporal/conversion/
tags:
  - functions
  - temporal
  - conversion
generated: true
---

Reference documentation for Expressif functions in the `temporal/conversion` scope.

| Name | Overview |
|:-----|:---------|
| [`datetime-to-date`]({{ '/functions/temporal/conversion/datetime-to-date/' | relative_url }}) | Returns the date at midnight of the argument dateTime. |
| [`datetime-to-unix`]({{ '/functions/temporal/conversion/datetime-to-unix/' | relative_url }}) | Returns the elapsed seconds since 1970-01-01T00:00:00Z, including fractional seconds. |
| [`datetimeoffset-to-utc-datetime`]({{ '/functions/temporal/conversion/datetimeoffset-to-utc-datetime/' | relative_url }}) | Returns the UTC date and clock time represented by an offset-bearing datetime, discarding the offset. |
| [`invalid-to-date`]({{ '/functions/temporal/conversion/invalid-to-date/' | relative_url }}) | Returns the dateTime argument except if the value is not a valid dateTime then it returns the parameter value. |
| [`null-to-date`]({{ '/functions/temporal/conversion/null-to-date/' | relative_url }}) | Returns the dateTime argument except if the value is `null` then it returns the parameter value. |
| [`unix-to-datetime`]({{ '/functions/temporal/conversion/unix-to-datetime/' | relative_url }}) | Converts seconds since 1970-01-01T00:00:00Z to a UTC date-time. |
