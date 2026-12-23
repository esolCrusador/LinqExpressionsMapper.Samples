using System.Linq.Expressions;
using LinqExpressionsMapper;

namespace Sample02;

/// <summary>
/// Two ways to reach the same registered projection:
///  1. <c>Mapper.Register(...)</c> once at startup, then
///     <c>Mapper.From&lt;Student&gt;().To&lt;StudentModel&gt;().GetExpression()</c>
///     anywhere an <c>Expression&lt;Func&lt;Student, StudentModel&gt;&gt;</c> is needed;
///  2. <c>Project().To&lt;T&gt;(p =&gt; p.Using&lt;TSelect&gt;())</c>, which names the
///     select container explicitly (auto-registering it on first use).
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) =>
        SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        Mapper.Register(new StudentModelMapper());

        // (1) Expression-level API: pull the cached expression out of Mapper
        //     and use it with a plain Select.
        Expression<Func<Student, StudentModel>> expression =
            Mapper.From<Student>().To<StudentModel>().GetExpression();

        var viaExpression = context.Students
            .OrderBy(s => s.Id)
            .Select(expression)
            .ToList();

        // (2) Queryable-level API: Project().To with an explicit Using<TSelect>().
        var viaProjectUsing = context.Students
            .OrderBy(s => s.Id)
            .Project().To<StudentModel>(p => p.Using<StudentModelMapper>())
            .ToList();

        var lines = new List<string> { "Mapper.From<Student>().To<StudentModel>().GetExpression():" };
        lines.AddRange(viaExpression.Select(m => $"  {m.StudentId}: {m.FullName}"));
        lines.Add("Project().To<StudentModel>(p => p.Using<StudentModelMapper>()):");
        lines.AddRange(viaProjectUsing.Select(m => $"  {m.StudentId}: {m.FullName}"));
        return lines;
    }

    public class StudentModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
    }

    public class StudentModelMapper : ISelectExpression<Student, StudentModel>
    {
        public Expression<Func<Student, StudentModel>> GetSelectExpression() =>
            student => new StudentModel
            {
                StudentId = student.Id,
                FullName = student.FirstMidName + " " + student.LastName,
            };
    }
}
