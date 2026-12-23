using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample05;

/// <summary>
/// One container class implements several mapping contracts and is marked
/// <see cref="IMultipleMappings"/>. A single
/// <c>Mapper.RegisterAll(new AllMappers())</c> registers every projection and
/// properties mapper on the type (found via reflection interface maps), so
/// feature code can depend on plain <c>Project().To&lt;T&gt;()</c> /
/// <c>Mapper.From(...).To&lt;T&gt;()</c> without knowing the container types.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Mapper.RegisterAll(new AllMappers());

        var students = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>()
            .ToList();

        // Reverse direction (model -> entity) through the registered
        // IPropertiesMapper<CourseModel, Course>.
        var revisedModel = new CourseModel { CourseId = 4022, CourseName = "Microeconomics (revised)" };
        var revisedCourse = Mapper.From(revisedModel).To<Course>().Map();

        // Dynamic select registered by the same container.
        var enrollments = context.Enrollments
            .OrderBy(e => e.EnrollmentID)
            .Project().To<EnrollmentModel>()
            .ToList();

        var lines = new List<string> { "Students with courses (ISelectExpression<Student, StudentModel>):" };
        lines.AddRange(students.Select(s =>
            $"  {s.StudentId}: {s.FullName} -> {string.Join(", ", s.Courses.Select(c => c.CourseName))}"));
        lines.Add("Model -> entity mapping (IPropertiesMapper<CourseModel, Course>):");
        lines.Add($"  {revisedCourse.CourseID}: {revisedCourse.Title}");
        lines.Add("Enrollments (ISelectDynamicExpression<Enrollment, EnrollmentModel>):");
        lines.AddRange(enrollments.Select(e => $"  {e.EnrollmentId}: {e.GradeText}"));
        return lines;
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public IEnumerable<CourseModel> Courses { get; set; } = Enumerable.Empty<CourseModel>();
    }

    public class CourseModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
    }

    public class EnrollmentModel
    {
        public int EnrollmentId { get; set; }
        public string GradeText { get; set; } = string.Empty;
    }

    public class AllMappers : IMultipleMappings,
        ISelectExpression<Student, StudentModel>,
        ISelectExpression<Course, CourseModel>,
        IPropertiesMapper<CourseModel, Course>,
        ISelectDynamicExpression<Enrollment, EnrollmentModel>
    {
        public Expression<Func<Student, StudentModel>> GetSelectExpression()
        {
            Expression<Func<Student, StudentModel>> select = student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
            };

            select = select.AddMemberInit(
                s => s.Enrollments.Select(e => e.Course),
                m => m.Courses,
                Mapper.From<Course>().To<CourseModel>().Using<AllMappers>());

            return select;
        }

        public void MapProperties(CourseModel source, Course dest)
        {
            dest.CourseID = source.CourseId;
            dest.Title = source.CourseName;
        }

        // The Course -> CourseModel projection paired with the reverse
        // properties mapping above. Explicit for the same signature reason.
        Expression<Func<Course, CourseModel>> ISelectExpression<Course, CourseModel>.GetSelectExpression() =>
            course => new CourseModel { CourseId = course.CourseID, CourseName = course.Title };

        // Explicit: the public GetSelectExpression() above already implements
        // ISelectExpression<Student, StudentModel> with the same signature.
        Expression<Func<Enrollment, EnrollmentModel>> ISelectExpression<Enrollment, EnrollmentModel>.GetSelectExpression() =>
            enrollment => new EnrollmentModel
            {
                EnrollmentId = enrollment.EnrollmentID,
                GradeText = enrollment.Grade == null ? "not graded" : enrollment.Grade.Value.ToString(),
            };
    }
}
