# Sample 01 — Simple select: hand-written vs `Project().To<T>()`

## What it teaches

The core idea of the library: write a projection **once** as an
`ISelectExpression<TSource, TDest>` class, register it with `Mapper.Register`,
and reuse it everywhere via `queryable.Project().To<TDest>()` — instead of
copying the same `Select` lambda at every call site.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container via
Testcontainers, seeded automatically).

From the repository root:

```bash
dotnet run --project samples/01-simple-select/Sample01.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/01-simple-select/Sample01.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
Hand-written Select:
  1: Carson Alexander (2010-09-01)
  2: Meredith Alonso (2012-09-01)
  3: Arturo Anand (2013-09-01)
  4: Gytis Barzdukas (2012-09-01)
  5: Yan Li (2012-09-01)
Via Mapper.Project().To<StudentModel>():
  1: Carson Alexander (2010-09-01)
  2: Meredith Alonso (2012-09-01)
  3: Arturo Anand (2013-09-01)
  4: Gytis Barzdukas (2012-09-01)
  5: Yan Li (2012-09-01)
```

(Testcontainers lifecycle log lines on stderr are omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: same projection written by hand, then via `Mapper`+`Project().To<T>()`; contains `StudentModel` and `StudentModelMapper : ISelectExpression<Student, StudentModel>` |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample01.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `StudentModelMapper.GetSelectExpression()` returns the
  `Expression<Func<Student, StudentModel>>` — a tree, not a delegate, so EF
  Core can translate it to SQL.
- `Mapper.Register(...)` caches the built expression (factory invoked once).
- `Project().To<StudentModel>()` looks the expression up in the cache and
  applies `Queryable.Select` with it.
- `Program.RunDemo(context)` returns the printed lines as data, which is how
  the automated test in `tests/LinqExpressionsMapper.Samples.Tests` asserts
  this output.

## Adapt it yourself

Replace `Student`/`StudentModel` with your entity/DTO pair, keep the mapper
class shape (`ISelectExpression<TEntity, TDto>` returning a `Select`-style
lambda), and register it once at startup. If your DTO should be its own
container, implement `ISelectExpression<Student, StudentModel>` on the DTO
itself and skip registration entirely (see sample 06).

## Try breaking it

Delete the `Mapper.Register(new StudentModelMapper());` line and re-run: the
second half now fails with `NotSupportedException: Convert expression for
...Student -> ...StudentModel does not exist.` — `Project().To<T>()` has no
registered projection and `StudentModel` is not its own select container.
