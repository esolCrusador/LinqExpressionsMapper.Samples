using System.ComponentModel;
using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample09;

/// <summary>
/// Two composable query helpers:
///  1. <see cref="IFilterExpression{TEntity}"/> — a filter object publishes
///     expression segments; <c>GetFilter()</c> ANDs them into one predicate
///     (empty filter = match-all). Optional criteria are simply omitted.
///  2. <c>Sort("path", direction)</c> / <c>ThenSort(...)</c> — dynamic
///     ordering by dotted member path, e.g. <c>"Enrollments.Count"</c>.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Mapper.Register(new StudentModelMapper());

        var filter = new StudentFilter
        {
            ContainsInName = new[] { "a", "b" },
            EnrollmentMinDate = new DateTime(2002, 1, 1),
            MinCourses = 2,
            MaxCourses = 3,
        };

        var filtered = context.Students
            .Where(filter.GetFilter())
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>()
            .ToList();

        var sorted = context.Students
            .Sort("Enrollments.Count", ListSortDirection.Descending)
            .ThenSort("LastName", ListSortDirection.Ascending)
            .Project().To<StudentModel>()
            .ToList();

        var lines = new List<string>
        {
            "Filtered (name contains 'a'/'b', enrolled >= 2 courses):",
        };
        lines.AddRange(filtered.Select(m => $"  {m.StudentId}: {m.FullName}"));
        lines.Add("Sorted by Enrollments.Count desc, then LastName asc:");
        lines.AddRange(sorted.Select(m => $"  {m.StudentId}: {m.FullName} ({m.EnrollmentsCount} enrollments)"));
        return lines;
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int EnrollmentsCount { get; set; }
    }

    public class StudentModelMapper : ISelectExpression<Student, StudentModel>
    {
        public Expression<Func<Student, StudentModel>> GetSelectExpression() =>
            student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
                EnrollmentsCount = student.Enrollments.Count,
            };
    }

    public class StudentFilter : IFilterExpression<Student>
    {
        public string[]? ContainsInName { get; set; }
        public DateTime? EnrollmentMinDate { get; set; }
        public int? MinCourses { get; set; }
        public int? MaxCourses { get; set; }

        public IEnumerable<Expression<Func<Student, bool>>> GetFilterExpressions()
        {
            // FirstName or LastName contains any of the given fragments.
            if (ContainsInName != null)
            {
                var containsFilters = ContainsInName.Select(c =>
                {
                    Expression<Func<Student, bool>> filter =
                        student => student.FirstMidName.Contains(c) || student.LastName.Contains(c);
                    return filter;
                });

                // Combine the segments with OR.
                yield return containsFilters.Combine(Expression.OrElse);
            }

            if (EnrollmentMinDate.HasValue)
            {
                yield return student => student.EnrollmentDate >= EnrollmentMinDate.Value;
            }

            if (MinCourses.HasValue)
            {
                yield return student => student.Enrollments.Count >= MinCourses.Value;
            }

            if (MaxCourses.HasValue)
            {
                yield return student => student.Enrollments.Count <= MaxCourses.Value;
            }
        }
    }
}
