using LinqExpressionsMapper;
using Microsoft.EntityFrameworkCore;

namespace Sample04;

/// <summary>
/// <see cref="IPropertiesMapper{TSource, TDest}"/> maps already-materialized
/// objects property by property (no expression tree, no SQL translation).
/// Use it for in-memory mapping: <c>Mapper.From(source).To&lt;T&gt;()</c> for a
/// single object and <c>enumerable.Map().To&lt;T&gt;()</c> for a sequence.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Mapper.Register(new EnrollmentModelMapper());

        // Entities are loaded first; mapping then happens in memory.
        var enrollments = context.Enrollments
            .Include(e => e.Course)
            .OrderBy(e => e.EnrollmentID)
            .AsEnumerable()
            .ToList();

        // Single object (implicit conversion to the destination type).
        EnrollmentModel first = Mapper.From(enrollments[0]).To<EnrollmentModel>();

        // Whole sequence.
        var models = enrollments.Map().To<EnrollmentModel>().ToList();

        var lines = new List<string>
        {
            "Single mapping (Mapper.From(enrollment).To<EnrollmentModel>()):",
            $"  {first.EnrollmentId}: {first.CourseTitle} - {first.GradeText}",
            "Sequence mapping (enrollments.Map().To<EnrollmentModel>()):",
        };
        lines.AddRange(models.Select(m => $"  {m.EnrollmentId}: {m.CourseTitle} - {m.GradeText}"));
        return lines;
    }

    public class EnrollmentModel
    {
        public int EnrollmentId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string GradeText { get; set; } = string.Empty;
    }

    public class EnrollmentModelMapper : IPropertiesMapper<Enrollment, EnrollmentModel>
    {
        public void MapProperties(Enrollment source, EnrollmentModel dest)
        {
            dest.EnrollmentId = source.EnrollmentID;
            dest.CourseTitle = source.Course.Title;
            dest.GradeText = source.Grade?.ToString() ?? "not graded";
        }
    }
}
