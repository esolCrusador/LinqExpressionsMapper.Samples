# Sample 14 — `AggregateExpressions`: folding filter predicates into one query

## What it teaches

`AggregateExpressions(resultSelector)` folds a list of
`Expression<Func<TSource, TResult>>` into a single expression by repeatedly
applying a combining selector (left-associative). The classic use is
combining filter predicates that you built in a loop — here, one predicate
per course title, OR-ed together, plus an AND-combination via the params
overload. The folded result is one ordinary predicate expression, so EF
Core translates it to a single `WHERE` clause.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container
via Testcontainers, seeded automatically).

From the repository root:

```bash
dotnet run --project samples/14-aggregate-expressions/Sample14.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/14-aggregate-expressions/Sample14.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
AggregateExpressions((a, b) => a || b) over course predicates:
  Carson Alexander: Chemistry (A)
  Carson Alexander: Microeconomics (B)
  Meredith Alonso: Chemistry (B)
  Arturo Anand: Microeconomics (C)
  Gytis Barzdukas: Chemistry (A)
  Yan Li: Chemistry (D)
AggregateExpressions((a, b) => a && b, ...) — grade A in Chemistry:
  Carson Alexander: Chemistry (A)
  Gytis Barzdukas: Chemistry (A)
```

(Testcontainers lifecycle log lines on stderr are omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: OR-fold of per-course predicates and AND-fold via the params overload, applied as EF `Where` over PostgreSQL data |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample14.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- Each predicate is its own `Expression<Func<Enrollment, bool>>` with its
  own parameter instance. The fold walks the list left to right: for every
  step it rebinds the result selector's two parameters to the accumulated
  body and the next expression's body, and rebinds the next expression's
  parameter to the accumulated parameter — so the result is a single
  lambda over one parameter.
- `(a, b) => a || b)` produces an `OrElse` tree the provider translates
  normally; `(a, b) => a && b)` (params overload) produces `AndAlso`.
- A one-element list folds to that element unchanged; an empty list throws
  (there is no sensible identity predicate to invent for you).
- `Program.RunDemo(context)` returns the printed lines as data, which is
  how the automated test in `tests/LinqExpressionsMapper.Samples.Tests`
  asserts this output.

## Adapt it yourself

This is the standard way to turn UI-driven filter building blocks (one
predicate per checked filter, role, or tenant rule) into a single
translatable query predicate without string-building or client-side
filtering. Swap `||` for `&&` when filters should narrow instead of widen.

## Try breaking it

Remove the `Where(chemistryOrMicro)` and instead materialize all
enrollments and filter with the compiled predicate in memory: results are
identical here, but the SQL `WHERE` disappears — with real data volumes
that distinction is the whole point of folding into one expression.
Then try folding an empty predicate list and observe the throw: guard
your call site ("no predicates → no filter") rather than catching it.
