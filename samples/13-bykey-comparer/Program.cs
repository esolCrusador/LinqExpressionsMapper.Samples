using LinqExpressionsMapper;

namespace Sample13;

/// <summary>
/// Shows <c>ByKeyComparer.For&lt;T&gt;().Key(selector)</c> from the
/// LinqExpressionsMapper library: a <c>Comparer&lt;T&gt;</c> that compares
/// models by a derived key, for APIs that accept an <c>IComparer&lt;T&gt;</c>
/// (here: <c>OrderBy</c>/<c>OrderByDescending</c> over PostgreSQL-loaded data).
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var lines = new List<string>();
        var students = context.Students.OrderBy(s => s.Id).ToList();
        var courses = context.Courses.OrderBy(c => c.CourseID).ToList();

        lines.Add("OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.LastName)):");
        foreach (var s in students.OrderBy(s => s, ByKeyComparer.For<Student>().Key(s => s.LastName)))
        {
            lines.Add($"  {s.LastName}, {s.FirstMidName}");
        }

        lines.Add("OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.EnrollmentDate)):");
        foreach (var s in students.OrderBy(s => s, ByKeyComparer.For<Student>().Key(s => s.EnrollmentDate)))
        {
            lines.Add($"  {s.EnrollmentDate:yyyy-MM-dd}: {s.FirstMidName} {s.LastName}");
        }

        lines.Add("OrderByDescending(..., ByKeyComparer.For<Course>().Key(c => c.Credits)):");
        foreach (var c in courses.OrderByDescending(c => c, ByKeyComparer.For<Course>().Key(c => c.Credits)))
        {
            lines.Add($"  {c.Title} ({c.Credits} credits)");
        }

        return lines;
    }
}
