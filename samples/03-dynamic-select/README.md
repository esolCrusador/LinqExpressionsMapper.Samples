# Sample 03 — Dynamic select (`ISelectDynamicExpression`)

## What it teaches

When a projection depends on **changing external state** (the classic case:
capturing `DateTime.Now`, a tenant id, a feature flag), a cached expression
tree goes stale. `ISelectDynamicExpression<TSource, TDest>` caches only the
factory *delegate*; `GetSelectExpression()` is re-invoked on every
resolution, so each query gets a fresh tree built from current state.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/03-dynamic-select/Sample03.csproj
```

## Expected output

```text
First resolution (CurrentTime = 2024-01-01):
  1: Carson Alexander captured 2024-01-01
Second resolution after CurrentTime changed to 2024-06-01:
  1: Carson Alexander captured 2024-06-01
Factory invocations: 2
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: registers a `DynamicStudentMapper`, projects twice with different `CurrentTime` values; contains `StudentModel`/`DynamicStudentMapper` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample03.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `DynamicStudentMapper.CurrentTime` stands in for external state (in real
  code: a clock, `TimeProvider`, tenant context…).
- The factory captures the *current* value into the expression
  (`CapturedAt = captured`), so EF Core sends it as a query parameter.
- `CallCount` proves the factory ran twice — with plain
  `ISelectExpression` the built tree would be cached after the first call
  and the second projection would still show `2024-01-01`.

## Adapt it yourself

Implement `ISelectDynamicExpression<TSource, TDest>` instead of
`ISelectExpression<TSource, TDest>` when the expression must be rebuilt per
use. Keep the factory cheap — it runs on every resolution. If the changing
state is a simple captured value, prefer the parameterized form
(`ISelectExpression<TSource, TDest, TParam>` + `WithParam(...)`, sample 10):
it caches per parameter value instead of rebuilding every time.

## Try breaking it

Change `DynamicStudentMapper` to implement plain
`ISelectExpression<Student, StudentModel>` (and register it the same way):
the second line now also shows `captured 2024-01-01` and
`Factory invocations` is gone/`1` — the expression was cached on first use
and the state change is invisible. That staleness is exactly what this
sample exists to avoid.
