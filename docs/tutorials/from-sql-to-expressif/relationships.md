---
layout: docs
title: Connect the tables
parent: From SQL to Expressif
grand_parent: Tutorials
nav_order: 2
permalink: /tutorials/from-sql-to-expressif/relationships/
---

Use [club.json and the CLI command](../#run-a-query) for each exercise. Try writing the pipeline before reading the solution.

## Find unused facilities

Which facility IDs occur in `facilities` but never in `bookings`? Both arrays use `facid`.

```sql
SELECT facid
FROM facilities
EXCEPT SELECT facid
FROM bookings;
```

**Expressif**

```expressif
.facilities | map(.facid)
| difference(.bookings | map(.facid))
```

**Result**

{% capture result %}
```json
[1,2,5]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility ID" %}

Reduce both arrays to comparable IDs. The argument to `difference` starts from the club record, so it can select bookings even after the left pipeline has reduced facilities to IDs. Reversing the inputs would look for broken references.

## Look up guest bookings

For each booking with `memid` zero, show its `bookid` and the facility name.

```sql
SELECT b.bookid, f.name
FROM bookings b
JOIN facilities f USING (facid)
WHERE b.memid = 0;
```

**Expressif**

```expressif
.bookings
| filter(.memid | is-zero)
| join(.facilities, .facid)
| map(tuple($key | .bookid, $value | .name))
```

**Result**

{% capture result %}
```json
[[2,"Squash Court"],[9,"Massage Room 1"],[10,"Massage Room 1"],[11,"Squash Court"],[12,"Squash Court"]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Booking ID|Facility" %}

Filter the bookings first. The join reads facilities from the club and uses the same `facid` selector on each side. Each match is a pair. In `map`, `$key` is the whole booking and `$value` is the matching facility. Repeated visits stay separate.

## Follow a referral

For each member with a referrer, show both first names, member first. Match `recommendedby` to `memid` in `members`.

```sql
SELECT m.firstname, r.firstname
FROM members m
JOIN members r ON m.recommendedby = r.memid;
```

**Expressif**

```expressif
.members
| join(.members, .recommendedby, .memid)
| map(tuple($key | .firstname, $value | .firstname))
```

**Result**

{% capture result %}
```json
[["Janice","Darren"],["Gerald","Darren"],["Nancy","Janice"]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Member|Referrer" %}

Supply separate selectors for the two roles. The left member names a referrer by ID and the right member supplies that ID. Null referrals have no match. This follows one link at a time. Read the pairs together to see Nancy → Janice → Darren.

[Compare the original self-join exercise](https://pgexercises.com/questions/joins/self2.html).

[Next lesson — Measure demand](../demand/)
