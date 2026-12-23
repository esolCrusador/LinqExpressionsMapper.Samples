# Sample 09 — Filter expressions and dynamic sorting

## What it teaches

Two query-composition helpers:

1. **`IFilterExpression<T>`** — a filter *object* publishes expression
   segments; `GetFilter()` ANDs them into one predicate. Optional criteria
   are omitted segments; an empty filter matches everything.
2. **`Sort("path", direction)` / `ThenSort(...)`** — dynamic ordering by
   dotted member path, including nested paths like `"Enrollments.Count"`.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/09-filter-and-sort/Sample09.csproj
```

## Expected output

```text
Filtered (name contains 'a'/'b', enrolled >= 2 courses):
  1: Carson Alexander
  4: Gytis Barzdukas
Sorted by Enrollments.Count desc, then LastName asc:
  1: Carson Alexander (2 enrollments)
  2: Meredith Alonso (2 enrollments)
  4: Gytis Barzdukas (2 enrollments)
  3: Arturo Anand (1 enrollments)
  5: Yan Li (1 enrollments)
```

Note Meredith Alonso is filtered *out*: `Contains("a")` is case-sensitive
and neither `"Meredith"` nor `"Alonso"` contains a lowercase `a`/`b`.

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: `StudentFilter : IFilterExpression<Student>`, registered `StudentModelMapper`, filter + sort queries |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample09.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- Each non-null filter property yields one
  `Expression<Func<Student, bool>>` segment; the name-fragment segments
  are OR-ed first via `Combine(Expression.OrElse)`, then `GetFilter()`
  ANDs all segments together (rebinding parameters so they share one
  `Student` parameter).
- `Sort` reflects over the member path and builds a real
  `Queryable.OrderBy`/`ThenBy` (or descending) call expression — EF Core
  translates `"Enrollments.Count"` into a correlated count subquery in
  `ORDER BY`. There are also overloads taking
  `IEnumerable<KeyValuePair<string, ListSortDirection>>` for several keys
  at once (first key starts the ordering, the rest continue it).
- Sorting composes with `Project().To<T>()`: ordering is applied to the
  entity query, projection afterwards.

## Adapt it yourself

This is the "search/filter DTO from the client" pattern: bind nullable
filter fields from the request, publish one segment per set field. Keep
paths in `Sort` server-side (they reflect over real members — a bad path
throws at query construction); map public sort keys to paths in your own
code before calling `Sort`.

## Try breaking it

Pass a bogus path, e.g. `Sort("Enrollments.Cnt", ...)`: query construction
throws (the member lookup finds nothing) before any SQL runs. And set
`MinCourses = null` (remove the segment): Arturo Anand (name contains
`a`, 1 enrollment) joins the filtered list — optional criteria really are
optional segments.
