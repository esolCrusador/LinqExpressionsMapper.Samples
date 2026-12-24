# Sample 15 — `AsyncEnumerableExtensions`: streaming and parallel async sequences

## What it teaches

The library's async-stream helpers (`System.Linq` namespace): `Prefetch`
keeps a bounded number of items in flight through a channel while
preserving order, `SelectAsync`/`TapAsync` apply async work per item,
`Batch` chunks a stream, and `Parallel(...).Execute(...)` runs a throttled
parallel transform streaming non-null results as they complete. All of it
composes directly on EF Core's `AsAsyncEnumerable()`.

## Run it

Prerequisite: Docker (the sample starts a disposable PostgreSQL container
via Testcontainers, seeded automatically).

From the repository root:

```bash
dotnet run --project samples/15-async-enumerable/Sample15.csproj
```

Alternative — long-lived database from the repo's compose file:

```bash
docker compose up -d
dotnet run --project samples/15-async-enumerable/Sample15.csproj -- --connection-string="Host=localhost;Port=25432;Database=school;Username=school;Password=school"
```

## Expected output

```text
AsAsyncEnumerable().Prefetch(2).SelectAsync(...) — students:
  Alexander, Carson
  Alonso, Meredith
  Anand, Arturo
  Barzdukas, Gytis
  Li, Yan
AsAsyncEnumerable().Batch(3) — enrollment batches:
  Batch 1: 3 enrollments
  Batch 2: 3 enrollments
  Batch 3: 2 enrollments
Parallel(...).Execute(...) — courses enriched in parallel:
  Chemistry (3 credits)
  Macroeconomics (4 credits)
  Microeconomics (3 credits)
```

(Testcontainers lifecycle log lines on stderr are omitted.)

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: EF async stream through `Prefetch` + `SelectAsync`, `Batch(3)`, and a throttled `Parallel(...).Execute(...)` enrichment |
| `Data.cs` | Entities (`Student`, `Course`, `Enrollment`), EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` Testcontainers bootstrap |
| `Sample15.csproj` | `net10.0` exe; EF Core + Npgsql + Testcontainers; references the published `LinqExpressionsMapper` NuGet package |

## How it works

- `Prefetch(count, ct)` runs a producer task filling a bounded channel
  (`Channel.CreateBounded`, `FullMode.Wait`) while the consumer yields
  items as they arrive — the database/network stays ahead without loading
  everything, and order is preserved. A non-positive count throws
  `ArgumentOutOfRangeException` on enumeration.
- `SelectAsync` is `await foreach` + `await select(item)` per element;
  `Batch(size)` accumulates into arrays and yields full buckets plus the
  final partial one.
- `Parallel(options).Execute(selector)` bounds concurrency by
  `MaxDegreeOfParallelism` (semaphore-throttled) and streams results
  through an unbounded channel in *completion* order; `null` results are
  skipped, and a throwing selector faults the stream. The demo sorts the
  collected lines because completion order is intentionally not
  deterministic.
- `Program.RunDemo(context)` is synchronous (the shared host contract),
  so the demo bridges once with `GetAwaiter().GetResult()` — safe in a
  console program with no synchronization context; in real app code you
  would `await foreach` directly.
- `Program.RunDemo(context)` returns the printed lines as data, which is
  how the automated test in `tests/LinqExpressionsMapper.Samples.Tests`
  asserts this output.

## Adapt it yourself

Use `Prefetch` when the source is a slow stream (EF, HTTP paging, files)
and the consumer does async work per item; use `Parallel(...).Execute`
for independent enrichment calls (HTTP, embeddings, image processing)
where output order doesn't matter — or collect and re-sort if it does.

## Try breaking it

Set `MaxDegreeOfParallelism = 1` and add `Thread.CurrentThread.ManagedThreadId`
to the enriched output: execution becomes sequential and completion order
equals input order. Then make the selector return `null` for
Microeconomics — it silently disappears from the output (null-skipping is
by design; filter explicitly if you need to observe skips). Finally try
`Prefetch(0, …)`: enumeration throws instead of silently disabling the
buffer.
