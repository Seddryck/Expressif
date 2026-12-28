---
layout: docs
title: "remove-line-end"
parent: "Character functions"
grand_parent: "Text functions"
nav_order: 40
has_toc: false
permalink: /functions/text/character/remove-line-end/
tags:
  - functions
  - text/character
generated: true
---

```
text →
remove-line-end() → text
```

Removes one trailing CR, LF or CRLF sequence.



## Parameters



This function has no parameters.

## Examples

{% raw %}
```expressif
"hello" | chomp → "hello"
```
{% endraw %}

## Behavior

Text without a final line ending stays unchanged, including empty text and trailing spaces. Earlier line endings are preserved. Null and unsupported inputs return null.

**Kind:** Function  
**Scope:** `text/character`  
**Aliases:** `chomp`
{: .member-reference }
