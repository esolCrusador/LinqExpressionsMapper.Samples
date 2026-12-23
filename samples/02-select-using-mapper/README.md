# Sample 02 — Select using Mapper: expression API and `Using<TSelect>()`

## What it teaches

The two lower-level entry points behind `Project().To<T>()`:

1. `Mapper.From<TSource>().To<TDest>().GetExpression()` — resolve the cached
   `Expression<Func<TSource, TDest>>` and use it with a plain `Select`.
2. `Project().To<TDest>(p => p.Using<TSelect>())` — name the select-container
   type explicitly; it is instantiated and registered on first use.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/02-select-using-mapper/Sample02.csproj
```

## Expected output

```text
Mapper.From<Student>().To<StudentModel>().GetExpression():
  1: Carson Alexander
  2: Meredith Alonso
  3: Arturo Anand
  4: Gytis Barzdukas
  5: Yan Li
Project().To<StudentModel>(p => p.Using<StudentModelMapper>()):
  1: Carson Alexander
  2: Meredith Alonso
  3: Arturo Anand
  4: Gytis Barzdukas
  5: Yan Li
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo (`RunDemo`): `Mapper.Register` + `From().To().GetExpression()`, then `Project().To<T>(p => p.Using<TSelect>())`; contains `StudentModel`/`StudentModelMapper` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample02.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `Mapper.Register(new StudentModelMapper())` stores the select factory in
  the static cache keyed by `(Student, StudentModel)`.
- `From<Student>().To<StudentModel>().GetExpression()` returns the cached
  expression tree; the demo feeds it to `context.Students.Select(expression)`.
- The `Using<TSelect>()` builder variant first checks the cache and only
  constructs/registers `TSelect` on a miss — so both calls can coexist
  without double registration.

## Adapt it yourself

Reach for `GetExpression()` when integrating with code that already accepts
an `Expression<Func<...>>` (custom query helpers, other libraries). Reach
for `Using<TSelect>()` when the call site should pin which container
provides the projection — e.g. two different `Project()` shapes for the
same pair in different modules (use different destination types to keep
them apart in the cache).

## Try breaking it

Remove the `Mapper.Register(...)` line: the first half still works via
`Using` in the second half registering… no — order matters: the first half
(`GetExpression()`) runs first and throws `NotSupportedException` because
nothing is registered yet and `StudentModel` is not self-selecting. Swap
the two halves and both succeed: `Using<TSelect>()` auto-registers, after
which the cache serves the expression-level call too.
