---
layout: docs
title: "Temporal functions"
parent: "Functions library"

nav_order: 60
has_children: true
has_toc: false
permalink: /functions/temporal-functions/
tags:
  - functions
  - temporal

generated: true
---

Reference documentation for Expressif functions in the `temporal` scope.

| Name | Overview |
|:-----|:---------|
| [`datetime-to-date`]({{ '/functions/temporal/conversion/datetime-to-date/' | relative_url }}) | Returns the date at midnight of the argument dateTime. |
| [`datetimeoffset-to-utc-datetime`]({{ '/functions/temporal/conversion/datetimeoffset-to-utc-datetime/' | relative_url }}) | Returns the UTC date and clock time represented by an offset-bearing datetime, discarding the offset. |
| [`invalid-to-date`]({{ '/functions/temporal/conversion/invalid-to-date/' | relative_url }}) | Returns the dateTime argument except if the value is not a valid dateTime then it returns the parameter value. |
| [`null-to-date`]({{ '/functions/temporal/conversion/null-to-date/' | relative_url }}) | Returns the dateTime argument except if the value is `null` then it returns the parameter value. |
