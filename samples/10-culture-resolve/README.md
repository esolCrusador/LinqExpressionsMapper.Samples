# Sample 10 — Culture-parameterized projections

## What it teaches

`ISelectExpression<TSource, TDest, TParam>` projections resolved per
parameter value with `WithParam(...)`. The sample localizes course titles:
pick the `CourseRes` row for the requested `Culture`, falling back to
`Culture.Default` inside the expression — so localization happens in SQL,
and the fallback needs no client-side code.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/10-culture-resolve/Sample10.csproj
```

## Expected output

```text
German (Culture.DE):
  1050: Chemie
  4022: Microeconomics
  4041: Macroeconomics
French (Culture.FR — no resources, falls back to Default):
  1050: Chemistry
  4022: Microeconomics
  4041: Macroeconomics
```

Only Chemistry has translations; the other courses show their `Default`
titles in both lists.

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo + `CourseModel : ISelectExpression<Course, CourseModel, Culture>` |
| `Data.cs` | Entities incl. `CourseRes` localized titles, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample10.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `WithParam(Culture.DE)` resolves (and caches, per parameter value) the
  expression built by `GetSelectExpression(Culture.DE)`; `Project().To<T>(c => c.WithParam(...))`
  is the queryable-level form, `Mapper.From<Course>().To<CourseModel>().WithParam(...).GetExpression()`
  the expression-level form.
- The fallback `(first matching culture) ?? (first Default)` is part of
  the expression tree: EF Core translates `FirstOrDefault` over the
  `CourseRes` collection to correlated subqueries with `LIMIT 1`.
- `System.Globalization.Culture` (and `SpecificCulture`) enums ship with
  the library; any parameter type works the same way (the lib tests use
  `string` suffixes).

## Adapt it yourself

Parameterize by tenant id, pricing date, feature flags — anything the
projection shape depends on. Prefer this over `ISelectDynamicExpression`
(sample 03) when the parameter space is finite: expressions are cached
per value instead of rebuilt on every resolution.

## Try breaking it

Remove the `?? … Culture.Default` fallback: requesting `Culture.FR`
(and `Culture.DE` for Microeconomics) dereferences null in the
projection — EF Core surfaces it as a translation/runtime failure
instead of the silent English fallback. The fallback term is what makes
partial translations safe.
