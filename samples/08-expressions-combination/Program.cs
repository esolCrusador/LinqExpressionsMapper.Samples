using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample08;

/// <summary>
/// Builds a nested projection the original 2015 way: start from empty
/// initializers and extend them step by step —
/// <c>InheritInit</c> for base members, <c>AddMemberInit</c> for a nested
/// student, an enum-to-string <c>GradeString</c>, and finally the enrollments
/// collection. The result is a single expression tree EF Core translates to
/// one SQL query (with joins/subqueries for the nested members).
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Expression<Func<Course, CourseBaseModel>> courseSelect =
            course => new CourseBaseModel
            {
                CourseId = course.CourseID,
                Title = course.Title,
            };

        Expression<Func<Enrollment, EnrollmentBaseModel>> enrollmentSelect =
            enrollment => new EnrollmentBaseModel
            {
                EnrollmentId = enrollment.EnrollmentID,
                Grade = enrollment.Grade,
            };

        Expression<Func<Student, StudentModel>> studentSelect =
            student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
            };

        Expression<Func<Enrollment, CourseEnrollmentModel>> enrollmentWithStudentsSelect =
            enrollment => new CourseEnrollmentModel();

        enrollmentWithStudentsSelect = enrollmentWithStudentsSelect.InheritInit(enrollmentSelect);

        enrollmentWithStudentsSelect = enrollmentWithStudentsSelect.AddMemberInit(
            enrollment => enrollment.Student,
            model => model.Student,
            studentSelect);

        enrollmentWithStudentsSelect = enrollmentWithStudentsSelect.AddMemberInit(
            enrollment => enrollment.Grade,
            model => model.GradeString,
            EnumExpressionExtensions.GetEnumToStringExpression<Grade?>(grade => grade.ToString()));

        Expression<Func<Course, CourseFullModel>> courseFullSelect =
            course => new CourseFullModel();

        courseFullSelect = courseFullSelect.InheritInit(courseSelect);

        courseFullSelect = courseFullSelect.AddMemberInit(
            course => course.Enrollments,
            model => model.Enrollments,
            enrollmentWithStudentsSelect);

        var courses = context.Courses
            .OrderBy(c => c.CourseID)
            .Select(courseFullSelect)
            .ToList();

        var lines = new List<string> { "Courses with enrollments (composed expression):" };
        foreach (var course in courses)
        {
            lines.Add($"  {course.CourseId}: {course.Title}");
            foreach (var enrollment in course.Enrollments)
            {
                lines.Add($"    #{enrollment.EnrollmentId} {enrollment.Student.FullName} - {enrollment.GradeString ?? "not graded"}");
            }
        }
        return lines;
    }

    public class CourseBaseModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    public class EnrollmentBaseModel
    {
        public int EnrollmentId { get; set; }
        public Grade? Grade { get; set; }
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
    }

    public class CourseEnrollmentModel : EnrollmentBaseModel
    {
        public StudentModel Student { get; set; } = null!;
        public string GradeString { get; set; } = string.Empty;
    }

    public class CourseFullModel : CourseBaseModel
    {
        public IEnumerable<CourseEnrollmentModel> Enrollments { get; set; } = Enumerable.Empty<CourseEnrollmentModel>();
    }
}
