---
layout: docs
title: "replace-substring"
parent: "Concatenation functions"
grand_parent: "Text functions"
nav_order: 140
has_toc: false
permalink: /functions/text/concatenation/replace-substring/
tags:
  - functions
  - text/concatenation
generated: true
---

```
text →
replace-substring(
    pattern: text,
    replacement: text
) → text
```

Replaces every non-overlapping occurrence of a literal substring in source order.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `pattern` | `text` | Yes | The literal substring to find. |
| `replacement` | `text` | Yes | The text to insert for each occurrence. |



## Examples

{% raw %}
```expressif
"one fish, two fish" | replace-substring("fish", "bird") → "one bird, two bird"
```
{% endraw %}

## Argument evaluation

- **`pattern`:** Evaluated once before the replacement in the enclosing context. In a field pipeline, `.field` reads the enclosing record.
- **`replacement`:** Evaluated once after the pattern in the enclosing context. In a field pipeline, `.field` reads the enclosing record.


## Behavior

Matching is ordinal and case-sensitive. An empty pattern leaves the input unchanged. Dollar signs and backslashes in the replacement are literal. An empty replacement deletes each match. With no matches the input stays unchanged.

Use `replace-chars` for a single character or `replace-slice` for a known position and length. Null and unsupported inputs return null.

**Kind:** Function  
**Scope:** `text/concatenation`  
**Aliases:** None
{: .member-reference }
