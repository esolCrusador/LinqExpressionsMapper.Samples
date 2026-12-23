using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Sample10;

public enum Grade { A, B, C, D, F }

public class Student
{
    public int Id { get; set; }
    public string FirstMidName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class Course
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public List<Enrollment> Enrollments { get; set; } = new();
    public List<CourseRes> CourseRes { get; set; } = new();
}

/// <summary>Localized course title. <see cref="Culture.Default"/> is the fallback row.</summary>
public class CourseRes
{
    public int CourseResId { get; set; }
    public int CourseID { get; set; }
    public Culture Culture { get; set; }
    public string Title { get; set; } = string.Empty;
    public Course Course { get; set; } = null!;
}

public class Enrollment
{
    public int EnrollmentID { get; set; }
    public int CourseID { get; set; }
    public int StudentId { get; set; }
    public Grade? Grade { get; set; }
    public Course Course { get; set; } = null!;
    public Student Student { get; set; } = null!;
}

/// <summary>
/// EF Core context over PostgreSQL. <see cref="CreateSeeded"/> creates the
/// schema and seeds deterministic data against any PostgreSQL database
/// (Testcontainers instance or the docker-compose service).
/// </summary>
public class SchoolContext : DbContext
{
    public SchoolContext(DbContextOptions<SchoolContext> options) : base(options) { }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<CourseRes> CourseRes => Set<CourseRes>();

    public static SchoolContext CreateSeeded(string connectionString)
    {
        var options = new DbContextOptionsBuilder<SchoolContext>()
            .UseNpgsql(connectionString)
            .Options;

        var context = new SchoolContext(options);
        context.Database.EnsureCreated();
        context.Seed();
        context.SaveChanges();
        return context;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Npgsql maps DateTime to timestamptz by default and rejects
        // Kind=Unspecified values; EnrollmentDate is a calendar date.
        modelBuilder.Entity<Student>()
            .Property(s => s.EnrollmentDate)
            .HasColumnType("timestamp without time zone");

        modelBuilder.Entity<Student>().HasKey(s => s.Id);
        modelBuilder.Entity<Course>().HasKey(c => c.CourseID);
        modelBuilder.Entity<Enrollment>().HasKey(e => e.EnrollmentID);
        modelBuilder.Entity<Student>()
            .HasMany(s => s.Enrollments).WithOne(e => e.Student)
            .HasForeignKey(e => e.StudentId);
        modelBuilder.Entity<Course>()
            .HasMany(c => c.Enrollments).WithOne(e => e.Course)
            .HasForeignKey(e => e.CourseID);
        modelBuilder.Entity<CourseRes>().HasKey(r => r.CourseResId);
        modelBuilder.Entity<Course>()
            .HasMany(c => c.CourseRes).WithOne(r => r.Course)
            .HasForeignKey(r => r.CourseID);
    }

    private void Seed()
    {
        var chemistry = new Course { CourseID = 1050, Title = "Chemistry", Credits = 3 };
        var micro = new Course { CourseID = 4022, Title = "Microeconomics", Credits = 3 };
        var macro = new Course { CourseID = 4041, Title = "Macroeconomics", Credits = 4 };
        Courses.AddRange(chemistry, micro, macro);

        CourseRes.AddRange(
            new CourseRes { CourseResId = 1, CourseID = 1050, Culture = Culture.Default, Title = "Chemistry", Course = chemistry },
            new CourseRes { CourseResId = 2, CourseID = 1050, Culture = Culture.DE, Title = "Chemie", Course = chemistry },
            new CourseRes { CourseResId = 3, CourseID = 1050, Culture = Culture.ES, Title = "Química", Course = chemistry },
            new CourseRes { CourseResId = 4, CourseID = 4022, Culture = Culture.Default, Title = "Microeconomics", Course = micro },
            new CourseRes { CourseResId = 5, CourseID = 4041, Culture = Culture.Default, Title = "Macroeconomics", Course = macro });

        Enrollment Enroll(Student student, Course course, Grade? grade, int id) => new()
        {
            EnrollmentID = id,
            StudentId = student.Id,
            CourseID = course.CourseID,
            Grade = grade,
            Student = student,
            Course = course,
        };

        var carson = new Student { Id = 1, FirstMidName = "Carson", LastName = "Alexander", EnrollmentDate = new DateTime(2010, 9, 1) };
        carson.Enrollments.Add(Enroll(carson, chemistry, Grade.A, 1));
        carson.Enrollments.Add(Enroll(carson, micro, Grade.B, 2));

        var meredith = new Student { Id = 2, FirstMidName = "Meredith", LastName = "Alonso", EnrollmentDate = new DateTime(2012, 9, 1) };
        meredith.Enrollments.Add(Enroll(meredith, chemistry, Grade.B, 3));
        meredith.Enrollments.Add(Enroll(meredith, macro, Grade.F, 4));

        var arturo = new Student { Id = 3, FirstMidName = "Arturo", LastName = "Anand", EnrollmentDate = new DateTime(2013, 9, 1) };
        arturo.Enrollments.Add(Enroll(arturo, micro, Grade.C, 5));

        var gytis = new Student { Id = 4, FirstMidName = "Gytis", LastName = "Barzdukas", EnrollmentDate = new DateTime(2012, 9, 1) };
        gytis.Enrollments.Add(Enroll(gytis, chemistry, Grade.A, 6));
        gytis.Enrollments.Add(Enroll(gytis, macro, Grade.A, 7));

        var yan = new Student { Id = 5, FirstMidName = "Yan", LastName = "Li", EnrollmentDate = new DateTime(2012, 9, 1) };
        yan.Enrollments.Add(Enroll(yan, chemistry, Grade.D, 8));

        Students.AddRange(carson, meredith, arturo, gytis, yan);
    }
}

/// <summary>
/// Runs a sample against PostgreSQL with zero required arguments:
/// by default a disposable Testcontainers PostgreSQL instance is started
/// (Docker required). Alternatively pass
/// <c>--connection-string="Host=localhost;Port=15432;Database=school;Username=school;Password=school"</c>
/// to use the repository's docker-compose service (or any PostgreSQL).
/// </summary>
public static class SchoolHost
{
    public static async Task<int> RunAsync(string[] args, Func<SchoolContext, IReadOnlyList<string>> run)
    {
        var connectionString = args
            .FirstOrDefault(a => a.StartsWith("--connection-string=", StringComparison.OrdinalIgnoreCase))
            ?.Substring("--connection-string=".Length);

        PostgreSqlContainer? container = null;
        try
        {
            if (connectionString is null)
            {
                container = new PostgreSqlBuilder()
                    .WithImage("postgres:17-alpine")
                    .WithDatabase("school")
                    .WithUsername("school")
                    .WithPassword("school")
                    .Build();

                await container.StartAsync();
                connectionString = container.GetConnectionString();
            }

            using var context = SchoolContext.CreateSeeded(connectionString);
            foreach (var line in run(context))
            {
                Console.WriteLine(line);
            }
            return 0;
        }
        finally
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }
        }
    }
}
