---
layout: docs
title: "summarize"
parent: "Grouping functions"
grand_parent: "Functions library"
nav_order: 100
has_toc: false
permalink: /functions/grouping/summarize/
tags:
  - functions
  - grouping
generated: true
---

```
grouping<K, T> →
summarize(
    expression: expression
) → dictionary<K, U>
```

Evaluates an expression once for each group and returns a dictionary from group keys to summary values.



## Parameters



| Name | Type | Required | Description |
|:-----|:-----|:---------|:------------|
| `expression` | `expression` | Yes | The expression evaluated against each group's value collection. |
## Examples

{% raw %}
```expressif
#{("BE" => {10, 20, 30}), ("FR" => {5, 15})} | summarize(sum) → !{("BE" => 60), ("FR" => 20)}
{
  {country := "BE", year := 2025, amount := 120},
  {country := "FR", year := 2025, amount := 90},
  {country := "BE", year := 2026, amount := 80},
  {country := "BE", year := 2025, amount := 30}
}
| group-by(.country)
| drill-down(.year)
| summarize(|> .amount | sum)
→ !{(T("BE", 2025) => 150), (T("BE", 2026) => 80), (T("FR", 2025) => 90)}
#{} | summarize(cardinality) → !{}
```
{% endraw %}

## Value shape

- Pipeline input: `grouping<K, T>`
- Returns: `dictionary<K, U>`
- `expression`: Receives `array<T>` and returns `U`.
- Nullability: The result is nullable when the pipeline input is nullable.

`T`, `U`, and other capital letters represent related value shapes. Repeated letters refer to the same shape within the contract.




## Argument evaluation

Visits each group in the incoming grouping and supplies its entire value collection to the expression.

- **`expression`:** Evaluated once per group against that group's entire value collection.

## Behavior

`summarize(|> .amount | sum)` is shorthand for `summarize(map(.amount) | sum)`. After `drill-down(.year)`, `.amount` reads the amount from each record in the current country and year group. `sum` adds those amounts once per group.

**Kind:** Function  
**Scope:** `grouping`  
**Aliases:** None
{: .member-reference }
