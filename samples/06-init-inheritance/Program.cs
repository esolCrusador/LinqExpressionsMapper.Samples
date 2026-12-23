using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample06;

/// <summary>
/// <c>InheritInit(baseExpression)</c> composes two projections: members
/// initialized by the base projection but not by the child projection are
/// copied into the child. The child model here only sets its own name and
/// enrollment count; <c>CourseId</c> comes from the base projection.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var baseCourses = context.Courses
            .OrderBy(c => c.CourseID)
            .Project().To<CourseBaseModel>()
            .ToList();

        var courses = context.Courses
            .OrderBy(c => c.CourseID)
            .Project().To<CourseModel>()
            .ToList();

        var lines = new List<string> { "Base projection (Course -> CourseBaseModel):" };
        lines.AddRange(baseCourses.Select(c => $"  {c.CourseId}: {c.Name}"));
        lines.Add("Child projection (Course -> CourseModel via InheritInit):");
        lines.AddRange(courses.Select(c => $"  {c.CourseId}: {c.Name} ({c.EnrollmentsCount} enrollments)"));
        return lines;
    }

    public class CourseBaseModel : ISelectExpression<Course, CourseBaseModel>
    {
        public int CourseId { get; set; }
        public string Name { get; set; } = string.Empty;

        Expression<Func<Course, CourseBaseModel>> ISelectExpression<Course, CourseBaseModel>.GetSelectExpression() =>
            course => new CourseBaseModel
            {
                CourseId = course.CourseID,
                Name = course.Title + "!",
            };
    }

    public class CourseModel : CourseBaseModel, ISelectExpression<Course, CourseModel>
    {
        public int EnrollmentsCount { get; set; }

        Expression<Func<Course, CourseModel>> ISelectExpression<Course, CourseModel>.GetSelectExpression()
        {
            Expression<Func<Course, CourseModel>> select = course => new CourseModel
            {
                // Deliberately no CourseId here — InheritInit copies it from the base projection.
                Name = course.Title,
                EnrollmentsCount = course.Enrollments.Count,
            };

            return select.InheritInit(Mapper.From<Course>().To<CourseBaseModel>().GetExpression());
        }
    }
}
