# Sample 12 — `Merge()`: key-based collection sync against EF Core

## What it teaches

`Merge()` — the collection-sync executor built on `JoinTo` — applied to
tracked EF Core entities. You describe the *desired* state of a collection
and register what to do for each difference:

- `Create(right)` — present in desired, missing in existing;
- `Update(left, right)` — present in both (gated by `IsChanged` when set);
- `Delete(left)` — present in existing, missing in desired;
- `CreateOrUpdate(left?, right)` / `DeleteOrUpdate(left, right?)` — the
  "upsert" hooks: on a matched pair **all three** update-family callbacks
  fire when not gated out;
- `CreateMany` / `DeleteMany` — batch versions receiving the full
  missing lists at the end.

The demo syncs two students' enrollments against desired course/grade
sets, mutates the tracked context inside the callbacks, and persists with
one `SaveChanges`. A trailing `ZipMerge` block shows positional syncing
(by index) for key-less lists.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container
via Testcontainers, seeded automatically).

From the repository root:

```bash
dotnet run --project samples/12-merge/Sample12.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/12-merge/Sample12.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
Merging desired enrollments for Carson Alexander:
  delete: Microeconomics grade B
Merging desired enrollments for Yan Li:
  update: Chemistry grade D -> B
  create: Microeconomics grade C
Carson Alexander now enrolled: Chemistry (A)
Yan Li now enrolled: Chemistry (B), Microeconomics (C)
ZipMerge — positional sync of assignment lists:
  unchanged: Essay
  unchanged: Lab
  create: Project
```

Note Carson's Chemistry row stays silent: it matches the desired grade,
and `IsChanged((e, d) => e.Grade != d.Grade)` suppresses the whole
update family for it. (Testcontainers lifecycle log lines on stderr are
omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: two `Merge()` syncs over tracked `Enrollment` entities (`IsChanged` + `Update`/`Create`/`Delete`), `SaveChanges`, re-read verification, and a `ZipMerge` positional demo |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample12.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `existing.JoinTo(desired).LeftKey(...).RightKey(...).Merge()` returns a
  fluent `MergeExecutor`; chain as many callbacks as you need, then
  `Execute()`.
- Internally the executor full-outer-joins both sides on the keys.
  Matched pairs fire `Update` **and** `CreateOrUpdate` **and**
  `DeleteOrUpdate` (all three) unless `IsChanged` returns false.
  Left-only elements fire `Delete` + `DeleteOrUpdate(left, default)`;
  right-only elements fire `Create` + `CreateOrUpdate(default, right)`.
- `Execute(missingInRight, missingInLeft)` optionally collects the
  left-only / right-only elements into caller lists; `CreateMany` /
  `DeleteMany` receive those lists at the end (they are auto-created only
  when the corresponding handler is registered).
- `Program.RunDemo(context)` returns the printed lines as data, which is
  how the automated test in `tests/LinqExpressionsMapper.Samples.Tests`
  asserts this output.

## Adapt it yourself

This is the shape used for role syncs, menu/step/entry synchronization,
and wizard-state reconciliation: load tracked entities, build the desired
list from your input model, register `Create` (add entity),
`Update` (copy fields), `Delete` (remove entity), call `Execute()`, then
`SaveChanges` once. Use `CreateOrUpdate` when replaced rows should keep
their identity, and `ZipMerge` when order — not a key — defines identity.

## Try breaking it

Remove the `IsChanged(...)` call: Carson suddenly prints an `update` line
for Chemistry (grade A -> A) — the executor cannot know nothing changed.
Then add a duplicate desired course for Yan: with key-based `Merge` the
extra copy becomes a second `create` attempt against the same course —
duplicate keys are the caller's responsibility, which is exactly why the
lib tests pin this behavior down.
