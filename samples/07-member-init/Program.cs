using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample07;

/// <summary>
/// <c>AddMemberInit(sourceMember, member, memberInit)</c> extends an existing
/// projection with one more initialized member: <c>PositiveGradedCourses</c>
/// is filled by projecting the *filtered* navigation
/// (<c>Enrollments.Where(Grade &lt;= C)</c>) through the registered
/// Course -&gt; CourseModel projection, without touching the base select.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Mapper.Register(new StudentWithCoursesMapper());

        var students = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentWithCoursesModel>()
            .ToList();

        var lines = new List<string> { "Students with positively graded courses (Grade <= C):" };
        foreach (var student in students)
        {
            var titles = student.PositiveGradedCourses.Select(c => c.Title).ToList();
            lines.Add($"  {student.StudentId}: {student.FullName} -> {(titles.Count == 0 ? "(none)" : string.Join(", ", titles))}");
        }
        return lines;
    }

    public class CourseModel : ISelectExpression<Course, CourseModel>
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;

        public Expression<Func<Course, CourseModel>> GetSelectExpression() =>
            course => new CourseModel { CourseId = course.CourseID, Title = course.Title };
    }

    public class StudentWithCoursesModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public IEnumerable<CourseModel> PositiveGradedCourses { get; set; } = Enumerable.Empty<CourseModel>();
    }

    public class StudentWithCoursesMapper : ISelectExpression<Student, StudentWithCoursesModel>
    {
        public Expression<Func<Student, StudentWithCoursesModel>> GetSelectExpression()
        {
            Expression<Func<Student, StudentWithCoursesModel>> select = student => new StudentWithCoursesModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
            };

            select = select.AddMemberInit(
                s => s.Enrollments.Where(e => e.Grade <= Grade.C).Select(e => e.Course),
                m => m.PositiveGradedCourses,
                Mapper.From<Course>().To<CourseModel>().GetExpression());

            return select;
        }
    }
}
