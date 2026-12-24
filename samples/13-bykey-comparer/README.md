# Sample 13 — `ByKeyComparer`: ordering by a derived key

## What it teaches

`ByKeyComparer.For<T>().Key(selector)` builds a `Comparer<T>` that compares
models by a derived key (using the key's default comparer). It's the shape
you want when a reusable component accepts an `IComparer<T>` — sorting
helpers, priority queues, tree nodes — but the comparison should be by a
property, not by the object itself. The same builder works with
string, numeric and date keys, ascending or descending.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container
via Testcontainers, seeded automatically). Data is loaded from PostgreSQL;
the ordering itself runs in memory.

From the repository root:

```bash
dotnet run --project samples/13-bykey-comparer/Sample13.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/13-bykey-comparer/Sample13.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.LastName)):
  Alexander, Carson
  Alonso, Meredith
  Anand, Arturo
  Barzdukas, Gytis
  Li, Yan
OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.EnrollmentDate)):
  2010-09-01: Carson Alexander
  2012-09-01: Meredith Alonso
  2012-09-01: Gytis Barzdukas
  2012-09-01: Yan Li
  2013-09-01: Arturo Anand
OrderByDescending(..., ByKeyComparer.For<Course>().Key(c => c.Credits)):
  Macroeconomics (4 credits)
  Chemistry (3 credits)
  Microeconomics (3 credits)
```

(Testcontainers lifecycle log lines on stderr are omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: `OrderBy`/`OrderByDescending` with `ByKeyComparer` over students/courses loaded from PostgreSQL |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample13.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `ByKeyComparer.For<Student>().Key(s => s.LastName)` returns a
  `ByKeyComparer<Student, string>` — a `Comparer<Student>` whose `Compare`
  projects both models to the key and compares keys with
  `Comparer<TKey>.Default`.
- `Enumerable.OrderBy(elementSelector, comparer)` and
  `OrderByDescending` accept the comparer directly; `OrderBy` is stable,
  so equal keys keep their input order (see the three 2012-09-01
  students and the two 3-credit courses).
- Comparing a null model throws `ArgumentException` — deliberately, so
  nulls surface as bugs instead of silently sorting first.
- `Program.RunDemo(context)` returns the printed lines as data, which is
  how the automated test in `tests/LinqExpressionsMapper.Samples.Tests`
  asserts this output.

## Adapt it yourself

Use it wherever an API takes `IComparer<T>`: `SortedList`, `PriorityQueue`
with a key-based priority, `List.Sort(comparer)`, custom tree/grid
sorting — bind the key selector once at the call site.

## Try breaking it

Pass a key selector that returns null for everyone (e.g.
`s => (string?)null`): `Comparer<string>.Default.Compare(null, null)`
returns 0, so the order silently becomes the input order. The comparer
only guards null *models*, not null *keys* — if null keys are a real
possibility in your data, project them to a sentinel (`s.Title ?? ""`)
in the selector.
