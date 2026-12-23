# Sample 11 — `JoinTo`: fluent in-memory joins with keys

## What it teaches

The library's `JoinTo` builder (port of the battle-tested Wisk.Common
utility): start from any two in-memory sequences, bind key selectors once
with `LeftKey(...).RightKey(...)`, then pick the join flavor — `Join`,
`LeftJoin` (with defaults and a `hasRight` flag), `RightJoin`,
`LeftGroupJoin`, `FullOuterJoin`. For one-to-many data the group join is
the honest shape: exactly one result per left element, with its group of
matches — instead of an inner-join cross-product you have to re-group.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container
via Testcontainers, seeded automatically). Data is loaded from PostgreSQL;
the joins themselves run in memory.

From the repository root:

```bash
dotnet run --project samples/11-join-to/Sample11.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/11-join-to/Sample11.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
JoinTo(...).Join — students and their enrollments:
  Carson Alexander -> Chemistry
  Carson Alexander -> Microeconomics
  Meredith Alonso -> Chemistry
  Meredith Alonso -> Macroeconomics
  Arturo Anand -> Microeconomics
  Gytis Barzdukas -> Chemistry
  Gytis Barzdukas -> Macroeconomics
  Yan Li -> Chemistry
JoinTo(...).LeftGroupJoin — one row per student:
  Carson Alexander: [Chemistry, Microeconomics]
  Meredith Alonso: [Chemistry, Macroeconomics]
  Arturo Anand: [Microeconomics]
  Gytis Barzdukas: [Chemistry, Macroeconomics]
  Yan Li: [Chemistry]
JoinTo(...).LeftJoin(hasRight) — courses with an A-grade enrollment:
  Chemistry -> Carson Alexander
  Chemistry -> Gytis Barzdukas
  Microeconomics -> (no A-grade enrollments)
  Macroeconomics -> Gytis Barzdukas
JoinTo(...).FullOuterJoin — students and A-grade enrollments:
  Carson Alexander -> Chemistry
  Meredith Alonso -> (no A-grade enrollment)
  Arturo Anand -> (no A-grade enrollment)
  Gytis Barzdukas -> Chemistry
  Gytis Barzdukas -> Macroeconomics
  Yan Li -> (no A-grade enrollment)
```

(Testcontainers lifecycle log lines on stderr are omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: `Join`, `LeftGroupJoin`, `LeftJoin` with the `hasRight` flag, and `FullOuterJoin` over students/enrollments loaded from PostgreSQL |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample11.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `source.JoinTo(right)` opens the builder; `.LeftKey(...)` /
  `.RightKey(...)` bind the key selectors and lock the generic key type.
- Terminal operations: `Join` (inner, BCL `Enumerable.Join` semantics),
  `LeftJoin`/`RightJoin` (outer, with a default value or a `hasRight`
  flag telling you whether a match was found), `LeftGroupJoin` (one row
  per left element with its whole right group — duplicates included
  rather than multiplied), `FullOuterJoin` (matched, left-only and
  right-only keys).
- The builder lives in the `System.Linq` namespace, so `using System.Linq;`
  is all you need.
- `Program.RunDemo(context)` returns the printed lines as data, which is
  how the automated test in `tests/LinqExpressionsMapper.Samples.Tests`
  asserts this output.

## Adapt it yourself

Swap students/enrollments for any two collections you need to correlate —
menu items with prices, wizard steps with completions, roles with users.
If a key can repeat on either side and you need "one row per left item",
reach for `LeftGroupJoin`; if you need the flattened pairs, `Join`.

## Try breaking it

Change the first demo from `LeftGroupJoin` to `Join` and study how Carson
gets *two* rows — one per enrollment. That multiplication is correct
inner-join behavior, but it is usually not what reporting code wants;
group joins keep the left side's shape intact. Then delete Yan's only
enrollment from `Data.cs` seed: he still appears in the group-join and
full-outer sections (with an empty group / a default right side).
