---
layout: docs
title: Measure demand
parent: From SQL to Expressif
grand_parent: Tutorials
nav_order: 3
permalink: /tutorials/from-sql-to-expressif/demand/
---

Use [club.json and the CLI command](../#run-a-query) for each exercise. Try writing the pipeline before reading the solution.

## Find morning starts

Which booking IDs start before noon on either day? Use `starttime` from `bookings`.

```sql
SELECT bookid
FROM bookings
WHERE EXTRACT(HOUR
FROM starttime) < 12;
```

**Expressif**

```expressif
.bookings
| filter(.starttime | hour | less-than(12))
| map(.bookid)
```

**Result**

{% capture result %}
```json
[0,1,4,6]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Booking ID" %}

The `hour` function extracts the two-digit local hour as text. The numeric comparison treats 08 as eight. Filtering by hour across both dates includes the 09:00 booking on July 4.

## Total the booked slots

How many half-hour slots did each booked facility sell? Group `bookings` by `facid` and sum slots.

```sql
SELECT facid, sum(slots)
FROM bookings
GROUP BY facid;
```

**Expressif**

```expressif
.bookings | group-by(.facid)
| summarize(map(.slots) | sum)
| map(tuple($key, $value))
```

**Result**

{% capture result %}
```json
[[3,2],[4,8],[6,8],[7,4],[8,4],[0,6]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility ID|Total slots" %}

Each group contains the bookings for one facility. Inside `summarize`, `map` extracts their slot counts and `sum` adds them. The final `map` pairs each facility ID with its total. Facility 0 has two bookings but six slots.

[Compare the original slot totals exercise](https://pgexercises.com/questions/aggregates/fachours.html).

## Keep busy facilities

Which facilities exceeded five booked slots over the two days? Keep the same totals from `bookings`.

```sql
SELECT facid, sum(slots)
FROM bookings
GROUP BY facid
HAVING sum(slots) > 5;
```

**Expressif**

```expressif
.bookings | group-by(.facid)
| summarize(map(.slots) | sum)
| map(tuple($key, $value))
| filter($1 | greater-than(5))
```

**Result**

{% capture result %}
```json
[[4,8],[6,8],[0,6]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility ID|Total slots" %}

Place `filter` after the totals exist. Within each tuple, `$0` is the facility ID and `$1` is the slot total. Filtering individual bookings at the start would discard both three-slot bookings for facility 0.

## Rank facilities with ties

Use `bookings` to rank facilities by total slots, busiest first. Show which facilities share each rank.

```sql
SELECT facid, sum(slots), rank() OVER (ORDER BY sum(slots) DESC)
FROM bookings
GROUP BY facid;
```

**Expressif**

```expressif
.bookings | group-by(.facid)
| summarize(map(.slots) | sum)
| map(tuple($key, $value))
| rank-by($1 -> :numeric | desc)
| map(tuple($key, $value))
```

**Result**

{% capture result %}
```json
[[1,[[4,8],[6,8]]],[3,[[0,6]]],[4,[[7,4],[8,4]]],[6,[[3,2]]]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Rank|Facility ID|Total slots" grouped=true %}

Start again with all six totals. The ranking key is the second field of each tuple. SQL repeats the rank on each row. Here each rank becomes a key whose value contains all tied tuples. Facilities 4 and 6 each sold eight slots, so facility 0 comes third.

[Return to From SQL to Expressif](../)
