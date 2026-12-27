---
layout: docs
title: "replace-regex"
parent: "Concatenation functions"
grand_parent: "Text functions"
nav_order: 120
has_toc: false
permalink: /functions/text/concatenation/replace-regex/
tags:
  - functions
  - text/concatenation
generated: true
---

```
text →
replace-regex(
    pattern: text,
    replacement: text
) → text
```

Replaces every non-overlapping regular expression match in source order.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `pattern` | `text` | Yes | The .NET regular expression to match. |
| `replacement` | `text` | Yes | The replacement template for each match. |



## Examples

{% raw %}
```expressif
"abc-123 def-456" | replace-regex("([a-z]+)-([0-9]+)", "$2:$1") → "123:abc 456:def"
```
{% endraw %}

## Argument evaluation

- **`pattern`:** Evaluated once before the replacement in the enclosing context. In a field pipeline, `.field` reads the enclosing record.
- **`replacement`:** Evaluated once after the pattern in the enclosing context. In a field pipeline, `.field` reads the enclosing record.


## Behavior

Inline options such as `(?i)` control matching. After a zero-width match, the search advances one position. An empty pattern matches every boundary, including the single boundary in empty text. Invalid patterns raise `RegexParseException`. Matching has a one-second timeout and raises `RegexMatchTimeoutException` on timeout.

Use `$1` for a numbered capture, `${name}` for a named capture and `$$` for a literal dollar sign. The replacement engine copies backslashes literally. An empty replacement deletes each match. With no matches the input stays unchanged.

Use `replace-chars` for a single character or `replace-slice` for a known position and length. Null and unsupported inputs return null.

**Kind:** Function  
**Scope:** `text/concatenation`  
**Aliases:** None
{: .member-reference }
