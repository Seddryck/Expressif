---
layout: docs
title: "remove-last-char"
parent: "Character functions"
grand_parent: "Text functions"
nav_order: 30
has_toc: false
permalink: /functions/text/character/remove-last-char/
tags:
  - functions
  - text/character
generated: true
---

```
text →
remove-last-char() → text
```

Removes the final character, treating CRLF as one line ending.



## Parameters



This function has no parameters.

## Examples

{% raw %}
```expressif
"hello" | chop → "hell"
```
{% endraw %}

## Behavior

An ordinary final character is one Unicode code point. Earlier line endings and spaces are preserved. Empty text stays empty. Null and unsupported inputs return null.

**Kind:** Function  
**Scope:** `text/character`  
**Aliases:** `chop`
{: .member-reference }
