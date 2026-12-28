---
layout: docs
title: Select and transform rows
parent: From SQL to Expressif
grand_parent: Tutorials
nav_order: 1
permalink: /tutorials/from-sql-to-expressif/rows/
---

Use [club.json and the CLI command](../#run-a-query) for each exercise. Try writing the pipeline before reading the solution.

## Find free facilities

Which facilities are free for members? Use `membercost` and `name` from `facilities`.

```sql
SELECT name
FROM facilities
WHERE membercost = 0;
```

**Expressif**

```expressif
.facilities
| filter(.membercost | is-zero)
| map(.name)
```

**Result**

{% capture result %}
```json
["Badminton Court","Table Tennis","Snooker Table","Pool Table"]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility" %}

Read left to right. The `filter` keeps whole facility records, so the following `map` can still read each name. Try stopping after `filter` to inspect the four records.

[Compare the original filtering exercise](https://pgexercises.com/questions/basic/where.html).

## Calculate the guest premium

How much extra does a guest pay per slot at each facility? Return its name and the difference between `guestcost` and `membercost`.

```sql
SELECT name, guestcost - membercost
FROM facilities;
```

**Expressif**

```expressif
.facilities
| map(tuple(.name, .guestcost | subtract(.membercost)))
```

**Result**

{% capture result %}
```json
[["Tennis Court 1",20],["Tennis Court 2",20],["Badminton Court",15.5],["Table Tennis",5],["Massage Room 1",45],["Massage Room 2",45],["Squash Court",14.0],["Snooker Table",5],["Pool Table",5]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility|Guest premium per slot" %}

Each tuple holds two columns. Inside `map`, `subtract` receives the guest price through the pipe while its argument reads the member price from the same facility. For Squash Court the calculation is 17.5 minus 3.5.

## Label member prices

Give every facility a free or paid label based on `membercost`.

```sql
SELECT name, CASE WHEN membercost = 0 THEN 'free' ELSE 'paid' END
FROM facilities;
```

**Expressif**

```expressif
.facilities
| map(tuple(.name, .membercost | switch(is-zero => "free", _ => "paid")))
```

**Result**

{% capture result %}
```json
[["Tennis Court 1","paid"],["Tennis Court 2","paid"],["Badminton Court","free"],["Table Tennis","free"],["Massage Room 1","paid"],["Massage Room 2","paid"],["Squash Court","paid"],["Snooker Table","free"],["Pool Table","free"]]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Facility|Member price" %}

Pass just the price to `switch`. It takes the first matching branch, with `_` as the fallback. Unlike the first exercise, this keeps all nine facilities.

## Build a surname index

List distinct surnames from `members` in alphabetical order, including the guest entry.

```sql
SELECT DISTINCT surname
FROM members ORDER BY surname;
```

**Expressif**

```expressif
.members | map(.surname) | distinct
| sort-by(neutral -> :text)
```

**Result**

{% capture result %}
```json
["Butters","Dare","GUEST","Joplette","Rownam","Smith","Tracy"]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Surname" %}

Project before removing duplicates. Darren and Tracy are different members but contribute just one Smith. Each sort input is already a surname, so `neutral` uses that value as the text key.

## Print name badges

Format each member as an uppercase surname, a space and the original `firstname` from `members`.

```sql
SELECT upper(surname) || ' ' || firstname
FROM members;
```

**Expressif**

```expressif
.members | map(.surname | upper | append-space | suffix(.firstname))
```

**Result**

{% capture result %}
```json
["GUEST GUEST","SMITH Darren","SMITH Tracy","ROWNAM Tim","JOPLETTE Janice","BUTTERS Gerald","TRACY Burton","DARE Nancy"]
```
{% endcapture %}
{% include tutorial-result.html result=result columns="Name badge" %}

Only the surname passes through `upper`. The `suffix` argument reads the first name from the member being mapped, preserving its original case.

[Next lesson — Connect the tables](../relationships/)
