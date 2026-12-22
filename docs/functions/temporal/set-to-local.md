---
layout: docs
title: "set-to-local"
parent: "Temporal functions"
grand_parent: "Functions library"
nav_order: 450
has_toc: false
permalink: /functions/temporal/set-to-local/
tags:
  - functions
  - temporal
generated: true
---

```
date-time | datetimeoffset →
set-to-local() → datetimeoffset
```

Assigns the system local UTC offset while preserving the local date and clock time.



## Parameters



This function has no parameters.







## Behavior

Invalid local times are rejected. Ambiguous local times use the standard offset.

**Kind:** Function  
**Scope:** `temporal`  
**Aliases:** None
{: .member-reference }
