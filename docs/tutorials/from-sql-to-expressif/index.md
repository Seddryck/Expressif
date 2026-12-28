---
layout: docs
title: From SQL to Expressif
parent: Tutorials
nav_order: 1
permalink: /tutorials/from-sql-to-expressif/
has_toc: false
---

Which facilities are free for members? Which see the most use? Work through these questions with the same small dataset, starting with a SQL query and following the data through an Expressif pipeline.

1. [Select and transform rows](rows/) with filters, calculations, conditional labels and distinct values.
2. [Connect the tables](relationships/) to find unused facilities, look up guest bookings and follow referrals.
3. [Measure demand](demand/) by time of day, total booked slots and rank.

## Run a query

[Install the CLI]({% link cli/installation.md %}) and save [club.json](club.json) in your working directory. No database server is needed. In Bash or PowerShell, try

```bash
expressif run '.bookings | count' --source club.json --output json
```

You should see `17`. Replace the expression inside the single quotes with any solution below. Each exercise starts from the same file. The SQL snippets assume the same subset of rows in tables named after the three arrays.

The outer JSON array contains **one club record**. The CLI runs the expression once for that record, so a pipeline starting with `.bookings` can still refer to `.facilities` in a join. Inside `filter` and `map`, a field such as `.facid` reads the current element of the array entering that call.

| Array | Fields | Sample |
|:--|:--|:--|
| `members` | `memid`, `firstname`, `surname`, `recommendedby` | IDs 0–7. ID 0 represents guests. A non-null referral points to another member. |
| `facilities` | `facid`, `name`, `membercost`, `guestcost` | All nine facilities, with prices per slot. |
| `bookings` | `bookid`, `facid`, `memid`, `starttime`, `slots` | IDs 0–16, covering July 3–4, 2012. Each slot lasts 30 minutes. |

Each result table gives names to the values in the pipeline output. Expand **Raw JSON** below the table to see exactly what the CLI returns. A tuple appears as an array, with its fields in column order. SQL results without `ORDER BY` may appear in a different order. The examples show the order produced for this file.

## Data and attribution

Adapted from Alisdair Owens’ [PostgreSQL Exercises](https://pgexercises.com/), copyright © 2013–2014 Alisdair Owens. The [source files](https://github.com/AlisdairO/pgexercises/tree/c226557fd393c6c977d4ec398caa5a4cec2089c4/database) are `clubdata-members.sql`, `clubdata-facilities.sql` and `clubdata-bookings.sql`. This extract keeps the original keys, omits unused columns, represents missing referrals as JSON null and uses a T separator in local timestamps. Keep the [full license notice](LICENSE.txt) with redistributed copies.
