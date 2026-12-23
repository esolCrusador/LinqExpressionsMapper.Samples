using System.Globalization;
using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample10;

/// <summary>
/// Parameterized select expressions: <see cref="CourseModel"/> implements
/// <c>ISelectExpression&lt;Course, CourseModel, Culture&gt;</c>, so the same
/// projection can be resolved per culture with
/// <c>Project().To&lt;CourseModel&gt;(c =&gt; c.WithParam(Culture.DE))</c>.
/// Missing translations fall back to the <see cref="Culture.Default"/> row —
/// the fallback is part of the expression, so it happens in SQL, not in code.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var german = context.Courses
            .OrderBy(c => c.CourseID)
            .Project().To<CourseModel>(c => c.WithParam(Culture.DE))
            .ToList();

        var french = context.Courses
            .OrderBy(c => c.CourseID)
            .Project().To<CourseModel>(c => c.WithParam(Culture.FR))
            .ToList();

        var lines = new List<string> { "German (Culture.DE):" };
        lines.AddRange(german.Select(c => $"  {c.CourseId}: {c.CourseName}"));
        lines.Add("French (Culture.FR — no resources, falls back to Default):");
        lines.AddRange(french.Select(c => $"  {c.CourseId}: {c.CourseName}"));
        return lines;
    }

    public class CourseModel : ISelectExpression<Course, CourseModel, Culture>
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;

        public Expression<Func<Course, CourseModel>> GetSelectExpression(Culture cultureId) =>
            course => new CourseModel
            {
                CourseId = course.CourseID,
                CourseName = (course.CourseRes.FirstOrDefault(r => r.Culture == cultureId)
                              ?? course.CourseRes.FirstOrDefault(r => r.Culture == Culture.Default))!
                    .Title,
            };
    }
}
