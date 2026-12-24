using LinqExpressionsMapper;
using Microsoft.EntityFrameworkCore;

namespace Sample12;

/// <summary>
/// Shows <c>Merge()</c> — the key-based collection sync built on
/// <c>JoinTo</c> — applied to tracked EF Core entities loaded from
/// PostgreSQL. The desired enrollment sets are merged into the persisted
/// ones: <c>Create</c>/<c>Update</c>/<c>Delete</c> callbacks mutate the
/// tracked context, then a single <c>SaveChanges</c> persists the diff.
/// <c>IsChanged</c> gates the update family so unchanged rows stay silent.
/// A short <c>ZipMerge</c> positional-sync demo follows.
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args) => SchoolHost.RunAsync(args, RunDemo);

    public static IReadOnlyList<string> RunDemo(SchoolContext context)
    {
        var lines = new List<string>();
        var courses = context.Courses.ToDictionary(c => c.CourseID, c => c.Title);

        // --- Carson (Id 1): desired = Chemistry only, grade unchanged (A).
        //     Expect: Delete of Microeconomics; NO update line (IsChanged).
        SyncEnrollments(context, studentId: 1,
            desired: new[] { (1050, (Grade?)Grade.A) }, courses, lines);

        // --- Yan (Id 5): desired = Chemistry (D -> B) + Microeconomics (new, C).
        //     Expect: Update of Chemistry, Create of Microeconomics.
        SyncEnrollments(context, studentId: 5,
            desired: new[] { (1050, (Grade?)Grade.B), (4022, (Grade?)Grade.C) }, courses, lines);

        context.SaveChanges();

        // --- Verify from the database after saving.
        foreach (int studentId in new[] { 1, 5 })
        {
            var now = context.Enrollments
                .Where(e => e.StudentId == studentId)
                .OrderBy(e => e.CourseID)
                .ToList();
            var student = context.Students.Single(s => s.Id == studentId);
            lines.Add($"{student.FirstMidName} {student.LastName} now enrolled: " +
                string.Join(", ", now.Select(e => $"{courses[e.CourseID]} ({e.Grade})")));
        }

        // --- ZipMerge: positional pairing by index (no keys involved).
        lines.Add("ZipMerge — positional sync of assignment lists:");
        var existingAssignments = new List<string> { "Essay", "Lab" };
        var desiredAssignments = new List<string> { "Essay", "Lab", "Project" };
        existingAssignments.ZipMerge(desiredAssignments)
            .Update((e, d) => lines.Add($"  unchanged: {d.Value}"))
            .Create(d => lines.Add($"  create: {d.Value}"))
            .Delete(e => lines.Add($"  delete: {e.Value}"))
            .Execute();

        return lines;
    }

    private static void SyncEnrollments(
        SchoolContext context,
        int studentId,
        (int CourseId, Grade? Grade)[] desired,
        IReadOnlyDictionary<int, string> courses,
        List<string> lines)
    {
        // Tracked entities: callback mutations are picked up by SaveChanges.
        var existing = context.Enrollments
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.EnrollmentID)
            .ToList();

        string studentName = context.Students
            .Where(s => s.Id == studentId)
            .Select(s => s.FirstMidName + " " + s.LastName)
            .Single();

        // Seeded rows use explicit EnrollmentIDs, so the identity sequence was
        // never advanced — hand out the next free keys explicitly.
        int nextEnrollmentId = context.Enrollments.Max(e => e.EnrollmentID) + 1;

        lines.Add($"Merging desired enrollments for {studentName}:");

        existing.JoinTo(desired)
            .LeftKey(e => e.CourseID)
            .RightKey(d => d.CourseId)
            .Merge()
            .IsChanged((e, d) => e!.Grade != d!.Grade)
            .Update((e, d) =>
            {
                lines.Add($"  update: {courses[e.CourseID]} grade {e.Grade} -> {d.Grade}");
                e.Grade = d.Grade;
            })
            .Create(d =>
            {
                context.Enrollments.Add(new Enrollment
                {
                    EnrollmentID = nextEnrollmentId++,
                    StudentId = studentId,
                    CourseID = d.CourseId,
                    Grade = d.Grade
                });
                lines.Add($"  create: {courses[d.CourseId]} grade {d.Grade}");
            })
            .Delete(e =>
            {
                context.Enrollments.Remove(e);
                lines.Add($"  delete: {courses[e.CourseID]} grade {e.Grade}");
            })
            .Execute();
    }
}
