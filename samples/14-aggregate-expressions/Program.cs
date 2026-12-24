using System.Linq.Expressions;
using LinqExpressionsMapper;
using Microsoft.EntityFrameworkCore;

namespace Sample14;

/// <summary>
/// Shows <c>AggregateExpressions(resultSelector)</c> from the
/// LinqExpressionsMapper library: fold a list of
/// <c>Expression&lt;Func&lt;TSource, TResult&gt;&gt;</c> into one by repeatedly
/// applying a combining selector (left-associative). The classic use —
/// OR-ing/AND-ing filter predicates built in a loop — is applied here as a
/// single EF-translatable <c>Where</c> over PostgreSQL data.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var lines = new List<string>();

        // OR-combine per-course predicates built in a list, then apply as one Where.
        var coursePredicates = new List<Expression<Func<Enrollment, bool>>>
        {
            e => e.Course.Title == "Chemistry",
            e => e.Course.Title == "Microeconomics"
        };
        var chemistryOrMicro = coursePredicates.AggregateExpressions((a, b) => a || b);

        lines.Add("AggregateExpressions((a, b) => a || b) over course predicates:");
        foreach (var e in context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .Where(chemistryOrMicro)
            .OrderBy(e => e.EnrollmentID))
        {
            lines.Add($"  {e.Student.FirstMidName} {e.Student.LastName}: {e.Course.Title} ({e.Grade})");
        }

        // Params overload: AND-combine grade/course predicates.
        Expression<Func<Enrollment, bool>> gradeA = e => e.Grade == Grade.A;
        Expression<Func<Enrollment, bool>> chemistry = e => e.Course.Title == "Chemistry";
        var aInChemistry = AggregateExpressionExtensions.AggregateExpressions(
            (a, b) => a && b, gradeA, chemistry);

        lines.Add("AggregateExpressions((a, b) => a && b, ...) — grade A in Chemistry:");
        foreach (var e in context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .Where(aInChemistry)
            .OrderBy(e => e.EnrollmentID))
        {
            lines.Add($"  {e.Student.FirstMidName} {e.Student.LastName}: {e.Course.Title} ({e.Grade})");
        }

        return lines;
    }
}
