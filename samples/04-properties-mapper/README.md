# Sample 04 — Properties mapper (in-memory mapping)

## What it teaches

`IPropertiesMapper<TSource, TDest>` maps **already materialized objects**
property by property — no expression tree, no SQL translation. Use it after
entities are loaded (`Mapper.From(source).To<TDest>()` for one object,
`enumerable.Map().To<TDest>()` for a sequence).

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/04-properties-mapper/Sample04.csproj
```

## Expected output

```text
Single mapping (Mapper.From(enrollment).To<EnrollmentModel>()):
  1: Chemistry - A
Sequence mapping (enrollments.Map().To<EnrollmentModel>()):
  1: Chemistry - A
  2: Microeconomics - B
  3: Chemistry - B
  4: Macroeconomics - F
  5: Microeconomics - C
  6: Chemistry - A
  7: Macroeconomics - A
  8: Chemistry - D
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: loads enrollments with `Include`, maps one object and the whole sequence; contains `EnrollmentModel`/`EnrollmentModelMapper : IPropertiesMapper<Enrollment, EnrollmentModel>` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample04.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `MapProperties(source, dest)` is plain imperative code — it can use
  navigations (`source.Course.Title`), null-coalescing and formatting that
  could never be translated to SQL. That's the point: mapping happens
  **after** the data is in memory.
- `Mapper.Register(...)` caches the `MapProperties` delegate for the
  `(Enrollment, EnrollmentModel)` pair.
- `Mapper.From(enrollments[0]).To<EnrollmentModel>()` converts implicitly
  via the builder's implicit operator (`.Map()` also works).
- `enrollments.Map().To<EnrollmentModel>()` maps a whole `IEnumerable`
  through the same cached delegate. The `To<T>(m => m.Using<TMapper>())`
  overload pins the mapper type explicitly.

## Adapt it yourself

If the destination type can own the mapping, implement
`IPropertiesMapper<TSource, TDest>` on `TDest` (or `TSource`) itself and
skip registration — resolution falls back to the instance. Use properties
mapping when the target shape needs logic SQL can't express, or when you
already hold the objects (DTO assembly, test data, cache materialization).
For query-time translation use `ISelectExpression` instead (samples 01–03).

## Try breaking it

Call `Mapper.From(enrollments[0]).To<EnrollmentModel>()` *without* the
`Mapper.Register(...)` line (and without implementing the interface on the
model): it throws `NotSupportedException` — no mapper is registered for the
pair and neither side implements `IPropertiesMapper`. Re-registering (or
implementing it on `EnrollmentModel`) fixes it without touching call sites.
