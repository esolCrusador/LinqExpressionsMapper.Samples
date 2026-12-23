using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample03;

/// <summary>
/// <see cref="ISelectDynamicExpression{TSource, TDest}"/> is for projections
/// whose expression depends on changing external state (the classic case is
/// capturing <c>DateTime.Now</c>). Mapper caches only the factory delegate and
/// re-invokes <c>GetSelectExpression()</c> on every resolution, unlike
/// <see cref="ISelectExpression{TSource, TDest}"/> whose built expression is
/// cached after the first call.
///
/// Here the "external state" is the mapper's <see cref="DynamicStudentMapper.CurrentTime"/>:
/// changing it between two resolutions changes the second projection, because
/// the factory ran again.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var mapper = new DynamicStudentMapper
        {
            CurrentTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        Mapper.Register(mapper);

        var first = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>()
            .ToList();

        // External state changes; the next resolution re-runs the factory.
        mapper.CurrentTime = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        var second = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>()
            .ToList();

        var lines = new List<string> { "First resolution (CurrentTime = 2024-01-01):" };
        lines.Add($"  {first[0].StudentId}: {first[0].FullName} captured {first[0].CapturedAt:yyyy-MM-dd}");
        lines.Add("Second resolution after CurrentTime changed to 2024-06-01:");
        lines.Add($"  {second[0].StudentId}: {second[0].FullName} captured {second[0].CapturedAt:yyyy-MM-dd}");
        lines.Add($"Factory invocations: {mapper.CallCount}");
        return lines;
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime CapturedAt { get; set; }
    }

    public class DynamicStudentMapper : ISelectDynamicExpression<Student, StudentModel>
    {
        public DateTime CurrentTime { get; set; }
        public int CallCount { get; private set; }

        public Expression<Func<Student, StudentModel>> GetSelectExpression()
        {
            CallCount++;
            var captured = CurrentTime;
            return student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
                CapturedAt = captured,
            };
        }
    }
}
