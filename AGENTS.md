# AGENTS.md — LinqExpressionsMapper.Samples

Runnable EF Core + PostgreSQL samples for the
[LinqExpressionsMapper lib](https://github.com/esolCrusador/LinqExpressionsMapper).
Samples consume the lib as the published **NuGet package**
(`PackageReference LinqExpressionsMapper`, pinned per sample `.csproj`) —
like any real consumer. There is no submodule anymore (removed when
4.2.1 shipped); bump the pinned version after publishing a new lib
release.

## Clone / build / run / test

```bash
git clone https://github.com/esolCrusador/LinqExpressionsMapper.Samples.git
dotnet build LinqExpressionsMapper.Samples.slnx
dotnet run --project samples/01-simple-select/Sample01.csproj        # no args: Testcontainers PostgreSQL + seed
dotnet test tests/LinqExpressionsMapper.Samples.Tests/LinqExpressionsMapper.Samples.Tests.csproj --filter "Category=Slow"
```

- Prerequisite for running/testing: **Docker** (Testcontainers). CI uses the
  GitHub runner's Docker; restore pulls the lib package from nuget.org.
- Long-lived alternative to Testcontainers: `docker compose up -d`, then pass
  `--connection-string="Host=localhost;Port=25432;..."`. Host port **25432**
  (not 5432) avoids clashing with other local PostgreSQL stacks — keep it.
- `global.json` pins SDK 10.0.100 `rollForward: latestMajor`. Samples target
  `net10.0` only and the lib comes from NuGet (msbuild picks its closest
  TFM), so a .NET 10 SDK suffices — CI installs only 10.x (don't add
  `include-prerelease` to setup-dotnet v4 steps, it's unsupported).
- Tests are **Slow tier only** (`Category=Slow`, shared Postgres fixture,
  exact console-output assertions). The lib's Fast tier lives in the lib repo.

## Adding a new sample

1. Create `samples/NN-name/` with `SampleNN.csproj` (copy an existing one:
   `net10.0`, Npgsql EF provider `10.0.*`, Testcontainers.PostgreSql,
   `PackageReference LinqExpressionsMapper` at the same pinned version as
   the sibling samples).
2. Copy `Data.cs` from a sibling sample (entities/context/`SchoolHost`),
   adjusting the namespace (`SampleNN`) and seed data only if the sample
   needs it. Each sample is deliberately self-contained — no shared code
   project.
3. `Program.cs`: classic `Program` class with
   `public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);`
   and `RunDemo(SchoolContext)` returning `IReadOnlyList<string>` lines.
   Main must never block (`Console.ReadKey` was the old EF6 sample's sin).
4. Run it with no args and capture the real output for `README.md`
   (Rx format: teaches / run / expected output / file-role table /
   how-it-works diagram / adapt-it / try-breaking-it).
5. Add a `[Fact]` in `tests/.../SampleTests.cs` asserting those exact lines
   (reset DB via fixture, then `SampleNN.SchoolContext.CreateSeeded(...)`).
6. Add the project to `LinqExpressionsMapper.Samples.slnx` and a row to the
   root README index.

## Hard-won lessons

- **NuGet order:** publish the lib first (tag → Trusted Publishing → listed
  on nuget.org), then bump the pinned `LinqExpressionsMapper` version in the
  sample csprojs here. Never commit a version that isn't published yet —
  CI restore would fail. (Pre-4.2.1 this repo used a git submodule +
  project reference; that scheme is retired.)
- **Testcontainers 4.17 API:** use `new PostgreSqlBuilder("postgres:17-alpine")`
  — the parameterless ctor + `.WithImage(...)` is obsolete (CS0618).
- **Npgsql DateTime trap:** `DateTime` maps to `timestamptz` by default and
  rejects `Kind=Unspecified`. `EnrollmentDate` is mapped to
  `timestamp without time zone` in `OnModelCreating` — keep that (or seed
  UTC values) when adding date/time columns. Captured-variable parameters
  inside projections should use `DateTimeKind.Utc` (see sample 03).
- **Postgres `Contains` is case-sensitive** and enum comparisons translate
  to ints — sample 09's expected output depends on both.
- `Mapper` registrations are process-global; each sample registers its own
  distinct model types, and the test collection runs sequentially
  (`[Collection("Postgres")]`) against one shared container.
- Old EF6/LocalDB stack (`packages.config`, `.mdf`, migrations) was retired
  in 2025/26 renewal — don't resurrect it; git history has it.
- **Seeded identity:** seed rows use explicit PKs, so the PostgreSQL identity
  sequence is never advanced — inserting rows via EF without explicit keys
  collides with seeded PKs (23505). Assign keys explicitly (sample 12 does
  `Max(EnrollmentID) + 1`).
- **JoinTo/Merge samples (11–12):** the lib features were ported from
  `D:\Public\Wisk\Libraries\Common\Wisk.Common` (`Extensions/JoinBuilder.cs`,
  `Extensions/MergeExecutor.cs`, `EnumerableExtensions.cs` join parts) into
  the lib's `Extensions/` under the `System.Linq` namespace. Excluded on
  purpose: `AggregateExpressions`, `Union` alias, `ByKeyComparer`,
  executable `Invoke`, dictionary-rebinder refactor. Merge semantics pinned
  by lib `MergeExecutorTests`: matched pairs fire all three update-family
  callbacks (gated by `IsChanged`); sample 12 demonstrates the gating.

## Conventions

- One folder per sample, numbered by teaching order; root README index must
  stay accurate.
- Author identity everywhere: **Boris Sotsky (esolCrusador)**, Apache-2.0.
