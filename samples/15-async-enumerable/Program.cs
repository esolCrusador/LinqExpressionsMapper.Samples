using LinqExpressionsMapper.Async;
using Microsoft.EntityFrameworkCore;

namespace Sample15;

/// <summary>
/// Shows <c>AsyncEnumerableExtensions</c> from the LinqExpressionsMapper
/// library over EF Core async streams: <c>Prefetch</c> (bounded-channel
/// lookahead), <c>SelectAsync</c>, <c>Batch</c>, and throttled parallel
/// execution with <c>Parallel(...).Execute(...)</c>.
/// The shared <c>SchoolHost</c> is synchronous, so the demo bridges with
/// <c>GetAwaiter().GetResult()</c> — safe here (console program, no
/// synchronization context).
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context) =>
        RunDemoAsync(context).GetAwaiter().GetResult();

    private static async Task<IReadOnlyList<string>> RunDemoAsync(SchoolContext context)
    {
        var lines = new List<string>();

        // 1) Stream students from EF, prefetch ahead, transform asynchronously.
        lines.Add("AsAsyncEnumerable().Prefetch(2).SelectAsync(...) — students:");
        await foreach (var line in context.Students
            .OrderBy(s => s.Id)
            .AsAsyncEnumerable()
            .Prefetch(2, CancellationToken.None)
            .SelectAsync(async s =>
            {
                await Task.Yield();
                return $"  {s.LastName}, {s.FirstMidName}";
            }))
        {
            lines.Add(line);
        }

        // 2) Batch the enrollment stream.
        lines.Add("AsAsyncEnumerable().Batch(3) — enrollment batches:");
        var batchNumber = 0;
        await foreach (var batch in context.Enrollments
            .OrderBy(e => e.EnrollmentID)
            .AsAsyncEnumerable()
            .Batch(3))
        {
            lines.Add($"  Batch {++batchNumber}: {batch.Length} enrollments");
        }

        // 3) Parallel enrichment; results stream in completion order, so
        //    the demo sorts them for deterministic output.
        lines.Add("Parallel(...).Execute(...) — courses enriched in parallel:");
        var courses = context.Courses.OrderBy(c => c.CourseID).ToList();
        var enriched = new List<string>();
        await foreach (var line in courses
            .Parallel(new ParallelOptions { MaxDegreeOfParallelism = 2 })
            .Execute(async (c, ct) =>
            {
                await Task.Yield();
                return (string?) $"  {c.Title} ({c.Credits} credits)";
            }))
        {
            enriched.Add(line);
        }

        lines.AddRange(enriched.OrderBy(line => line));

        return lines;
    }
}
