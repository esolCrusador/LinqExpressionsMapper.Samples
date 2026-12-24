using LinqExpressionsMapper;
using Microsoft.EntityFrameworkCore;

namespace Sample11;

/// <summary>
/// Shows the <c>JoinTo</c> fluent builder (from the LinqExpressionsMapper
/// library) over PostgreSQL-loaded data: inner join, group join, left join
/// with a has-right flag, and a full outer join. All the joining happens in
/// memory after loading; the library part is the builder API.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var lines = new List<string>();

        var students = context.Students.OrderBy(s => s.Id).ToList();
        var enrollments = context.Enrollments
            .Include(e => e.Course)
            .OrderBy(e => e.EnrollmentID)
            .ToList();
        var courses = context.Courses.OrderBy(c => c.CourseID).ToList();

        var studentNameById = students.ToDictionary(s => s.Id, s => $"{s.FirstMidName} {s.LastName}");

        // 1) Inner join: students × enrollments (only matched keys).
        lines.Add("JoinTo(...).Join — students and their enrollments:");
        foreach (var line in students.JoinTo(enrollments)
            .LeftKey(s => s.Id)
            .RightKey(e => e.StudentId)
            .Join((s, e) => $"  {s.FirstMidName} {s.LastName} -> {e.Course.Title}"))
        {
            lines.Add(line);
        }

        // 2) Group join: exactly one row per student, with the full group of
        //    enrollments (empty group when there is no match).
        lines.Add("JoinTo(...).LeftGroupJoin — one row per student:");
        foreach (var line in students.JoinTo(enrollments)
            .LeftKey(s => s.Id)
            .RightKey(e => e.StudentId)
            .LeftGroupJoin((s, group) =>
                $"  {s.FirstMidName} {s.LastName}: [{string.Join(", ", group.Select(e => e.Course.Title))}]"))
        {
            lines.Add(line);
        }

        // 3) Left join with the has-right flag: courses against A-grade
        //    enrollments only — Microeconomics has no A, so it hits the
        //    "no match" branch.
        var aEnrollments = enrollments.Where(e => e.Grade == Grade.A).ToList();
        lines.Add("JoinTo(...).LeftJoin(hasRight) — courses with an A-grade enrollment:");
        foreach (var line in courses.JoinTo(aEnrollments)
            .LeftKey(c => c.CourseID)
            .RightKey(e => e.CourseID)
            .LeftJoin((c, e, hasRight) =>
                hasRight
                    ? $"  {c.Title} -> {studentNameById[e!.StudentId]}"
                    : $"  {c.Title} -> (no A-grade enrollments)"))
        {
            lines.Add(line);
        }

        // 4) Full outer join: students against A-grade enrollments — students
        //    without an A show up with a default (null) right side.
        lines.Add("JoinTo(...).FullOuterJoin — students and A-grade enrollments:");
        foreach (var line in students.JoinTo(aEnrollments)
            .LeftKey(s => s.Id)
            .RightKey(e => e.StudentId)
            .FullOuterJoin((s, e) =>
                $"  {s?.FirstMidName ?? "(no student)"} {s?.LastName ?? ""} -> {e?.Course.Title ?? "(no A-grade enrollment)"}"))
        {
            lines.Add(line);
        }

        return lines;
    }
}
