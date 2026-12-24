# LinqExpressionsMapper.Samples

Runnable samples for [LinqExpressionsMapper](https://github.com/esolCrusador/LinqExpressionsMapper)
— a LINQ extensions library for Entity Framework and other .NET LINQ ORMs.
Each sample is a small, self-contained console program targeting
**.NET 10 + EF Core 10 + PostgreSQL** (via Npgsql). You define a projection
once (`ISelectExpression<...>`), register it with `Mapper`, and reuse it via
`queryable.Project().To<T>()` instead of copying `Select` lambdas everywhere.

## Prerequisites

- .NET SDK 10.0.100+ (`global.json` rolls forward to newer majors, e.g. 11)
- Docker (samples run against a disposable Testcontainers PostgreSQL by
  default; tests use the same mechanism)

## Clone

Samples consume the library as the published
[NuGet package](https://www.nuget.org/packages/LinqExpressionsMapper)
(pinned per sample in its `.csproj`, like any real consumer) — there is
no submodule to initialize:

```bash
git clone https://github.com/esolCrusador/LinqExpressionsMapper.Samples.git
```

## Run a sample

Every sample runs with **no arguments** — it starts a throw-away PostgreSQL
container, seeds deterministic ContosoUniversity-shaped data, prints results
and exits:

```bash
dotnet run --project samples/01-simple-select/Sample01.csproj
```

Prefer a long-lived database (inspect the data afterwards, reuse across
samples)? Use the compose service at the repo root, then pass its connection
string. Host port **25432** is used instead of 5432 to avoid clashing with
other local PostgreSQL stacks:

```bash
docker compose up -d
dotnet run --project samples/01-simple-select/Sample01.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
docker compose down        # add -v to drop the data volume
```

## Samples index

| # | Sample | Teaches |
| --- | --- | --- |
| 01 | [simple-select](samples/01-simple-select) | hand-written `Select` vs registered `ISelectExpression` + `Project().To<T>()` |
| 02 | [select-using-mapper](samples/02-select-using-mapper) | `Mapper.From<>().To<>().GetExpression()` and `Project().To<T>(p => p.Using<TSelect>())` |
| 03 | [dynamic-select](samples/03-dynamic-select) | `ISelectDynamicExpression`: factory re-invoked per resolution |
| 04 | [properties-mapper](samples/04-properties-mapper) | `IPropertiesMapper<,>`: `Mapper.From(x).To<T>()`, `enumerable.Map().To<T>()` |
| 05 | [register-all](samples/05-register-all) | `IMultipleMappings` + `Mapper.RegisterAll`: many contracts, one container |
| 06 | [init-inheritance](samples/06-init-inheritance) | `InheritInit`: compose base/child projections |
| 07 | [member-init](samples/07-member-init) | `AddMemberInit`: project a filtered navigation member |
| 08 | [expressions-combination](samples/08-expressions-combination) | building one big projection from parts, incl. enum-to-string expressions |
| 09 | [filter-and-sort](samples/09-filter-and-sort) | `IFilterExpression.GetFilter()` segments + dynamic `Sort`/`ThenSort` paths |
| 10 | [culture-resolve](samples/10-culture-resolve) | parameterized selects `WithParam(Culture.DE)` with in-SQL fallback |
| 11 | [join-to](samples/11-join-to) | fluent `JoinTo` builder: `Join` / `LeftJoin` / `LeftGroupJoin` / `FullOuterJoin` over keyed sequences |
| 12 | [merge](samples/12-merge) | `Merge()` collection sync (`Create`/`Update`/`Delete`, `IsChanged`, `ZipMerge`) applied to tracked EF entities |
| 13 | [bykey-comparer](samples/13-bykey-comparer) | ordering by a derived key with `ByKeyComparer.For<T>().Key(...)` |
| 14 | [aggregate-expressions](samples/14-aggregate-expressions) | folding per-course predicates with `AggregateExpressions((a, b) => a \|\| b)` into one EF query |
| 15 | [async-enumerable](samples/15-async-enumerable) | streaming EF results with `Prefetch`/`SelectAsync`/`Batch` and throttled parallel execution |

Each sample folder is self-explanatory: open the folder linked above to find
that feature's working example (`Program.cs`, runnable with `dotnet run`)
and its own README (what it teaches, expected output, file roles,
adaptation guide, "try breaking it").

## Tests

`tests/LinqExpressionsMapper.Samples.Tests` (xUnit + Shouldly) runs every
sample's demo logic against one shared Testcontainers PostgreSQL and asserts
the exact console output. These are **Slow tier** tests — Docker required:

```bash
dotnet test tests/LinqExpressionsMapper.Samples.Tests/LinqExpressionsMapper.Samples.Tests.csproj --filter "Category=Slow"
```

The library's own Fast-tier test suite (no Docker) lives in the
[LinqExpressionsMapper repo](https://github.com/esolCrusador/LinqExpressionsMapper).

## Layout

```text
samples/NN-name/        one folder per sample (Program.cs + Data.cs + README.md)
tests/                  Slow-tier sample tests (Testcontainers PostgreSQL fixture)
docker-compose.yaml     optional long-lived PostgreSQL (host port 25432)
LinqExpressionsMapper.Samples.slnx
```

## Author

**Boris Sotsky** — [github.com/esolCrusador](https://github.com/esolCrusador) ·
boris.sotsky@gmail.com

## License

Apache-2.0. See [LICENSE](LICENSE).
