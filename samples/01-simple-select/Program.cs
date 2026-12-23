using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample01;

/// <summary>
/// The same projection written twice:
///  1. as a hand-written Select lambda (the "before" way), and
///  2. as a registered ISelectExpression consumed via Project().To&lt;T&gt;().
/// Both query the same EF Core SQLite database and produce identical models.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        // (1) Hand-written projection — duplicated at every call site.
        var handwritten = context.Students
            .OrderBy(s => s.Id)
            .Select(student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
                EnrollmentDate = student.EnrollmentDate,
            })
            .ToList();

        // (2) The projection is defined once in StudentModelMapper, registered
        //     with Mapper, and reused through the cache via Project().To<T>().
        Mapper.Register(new StudentModelMapper());
        var viaMapper = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>()
            .ToList();

        var lines = new List<string> { "Hand-written Select:" };
        lines.AddRange(handwritten.Select(m => $"  {m.StudentId}: {m.FullName} ({m.EnrollmentDate:yyyy-MM-dd})"));
        lines.Add("Via Mapper.Project().To<StudentModel>():");
        lines.AddRange(viaMapper.Select(m => $"  {m.StudentId}: {m.FullName} ({m.EnrollmentDate:yyyy-MM-dd})"));
        return lines;
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime EnrollmentDate { get; set; }
    }

    public class StudentModelMapper : ISelectExpression<Student, StudentModel>
    {
        public Expression<Func<Student, StudentModel>> GetSelectExpression() =>
            student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
                EnrollmentDate = student.EnrollmentDate,
            };
    }
}
