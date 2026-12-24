using Shouldly;
using Xunit;

namespace LinqExpressionsMapper.Samples.Tests;

/// <summary>
/// One test per sample: runs the sample's demo logic against the shared
/// Testcontainers PostgreSQL and asserts the exact lines the console prints.
/// Slow tier — requires Docker (Testcontainers).
/// </summary>
[Collection("Postgres")]
public class SampleTests
{
    private readonly PostgresFixture _fixture;

    public SampleTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample01_SimpleSelect()
    {
        _fixture.ResetDatabase();
        using var context = Sample01.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample01.Program.RunDemo(context).ShouldBe(new[]
        {
            "Hand-written Select:",
            "  1: Carson Alexander (2010-09-01)",
            "  2: Meredith Alonso (2012-09-01)",
            "  3: Arturo Anand (2013-09-01)",
            "  4: Gytis Barzdukas (2012-09-01)",
            "  5: Yan Li (2012-09-01)",
            "Via Mapper.Project().To<StudentModel>():",
            "  1: Carson Alexander (2010-09-01)",
            "  2: Meredith Alonso (2012-09-01)",
            "  3: Arturo Anand (2013-09-01)",
            "  4: Gytis Barzdukas (2012-09-01)",
            "  5: Yan Li (2012-09-01)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample02_SelectUsingMapper()
    {
        _fixture.ResetDatabase();
        using var context = Sample02.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample02.Program.RunDemo(context).ShouldBe(new[]
        {
            "Mapper.From<Student>().To<StudentModel>().GetExpression():",
            "  1: Carson Alexander",
            "  2: Meredith Alonso",
            "  3: Arturo Anand",
            "  4: Gytis Barzdukas",
            "  5: Yan Li",
            "Project().To<StudentModel>(p => p.Using<StudentModelMapper>()):",
            "  1: Carson Alexander",
            "  2: Meredith Alonso",
            "  3: Arturo Anand",
            "  4: Gytis Barzdukas",
            "  5: Yan Li",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample03_DynamicSelect()
    {
        _fixture.ResetDatabase();
        using var context = Sample03.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample03.Program.RunDemo(context).ShouldBe(new[]
        {
            "First resolution (CurrentTime = 2024-01-01):",
            "  1: Carson Alexander captured 2024-01-01",
            "Second resolution after CurrentTime changed to 2024-06-01:",
            "  1: Carson Alexander captured 2024-06-01",
            "Factory invocations: 2",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample04_PropertiesMapper()
    {
        _fixture.ResetDatabase();
        using var context = Sample04.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample04.Program.RunDemo(context).ShouldBe(new[]
        {
            "Single mapping (Mapper.From(enrollment).To<EnrollmentModel>()):",
            "  1: Chemistry - A",
            "Sequence mapping (enrollments.Map().To<EnrollmentModel>()):",
            "  1: Chemistry - A",
            "  2: Microeconomics - B",
            "  3: Chemistry - B",
            "  4: Macroeconomics - F",
            "  5: Microeconomics - C",
            "  6: Chemistry - A",
            "  7: Macroeconomics - A",
            "  8: Chemistry - D",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample05_RegisterAll()
    {
        _fixture.ResetDatabase();
        using var context = Sample05.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample05.Program.RunDemo(context).ShouldBe(new[]
        {
            "Students with courses (ISelectExpression<Student, StudentModel>):",
            "  1: Carson Alexander -> Chemistry, Microeconomics",
            "  2: Meredith Alonso -> Chemistry, Macroeconomics",
            "  3: Arturo Anand -> Microeconomics",
            "  4: Gytis Barzdukas -> Chemistry, Macroeconomics",
            "  5: Yan Li -> Chemistry",
            "Model -> entity mapping (IPropertiesMapper<CourseModel, Course>):",
            "  4022: Microeconomics (revised)",
            "Enrollments (ISelectDynamicExpression<Enrollment, EnrollmentModel>):",
            "  1: A",
            "  2: B",
            "  3: B",
            "  4: F",
            "  5: C",
            "  6: A",
            "  7: A",
            "  8: D",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample06_InitInheritance()
    {
        _fixture.ResetDatabase();
        using var context = Sample06.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample06.Program.RunDemo(context).ShouldBe(new[]
        {
            "Base projection (Course -> CourseBaseModel):",
            "  1050: Chemistry!",
            "  4022: Microeconomics!",
            "  4041: Macroeconomics!",
            "Child projection (Course -> CourseModel via InheritInit):",
            "  1050: Chemistry (4 enrollments)",
            "  4022: Microeconomics (2 enrollments)",
            "  4041: Macroeconomics (2 enrollments)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample07_MemberInit()
    {
        _fixture.ResetDatabase();
        using var context = Sample07.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample07.Program.RunDemo(context).ShouldBe(new[]
        {
            "Students with positively graded courses (Grade <= C):",
            "  1: Carson Alexander -> Chemistry, Microeconomics",
            "  2: Meredith Alonso -> Chemistry",
            "  3: Arturo Anand -> Microeconomics",
            "  4: Gytis Barzdukas -> Chemistry, Macroeconomics",
            "  5: Yan Li -> (none)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample08_ExpressionsCombination()
    {
        _fixture.ResetDatabase();
        using var context = Sample08.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample08.Program.RunDemo(context).ShouldBe(new[]
        {
            "Courses with enrollments (composed expression):",
            "  1050: Chemistry",
            "    #1 Carson Alexander - A",
            "    #3 Meredith Alonso - B",
            "    #6 Gytis Barzdukas - A",
            "    #8 Yan Li - D",
            "  4022: Microeconomics",
            "    #2 Carson Alexander - B",
            "    #5 Arturo Anand - C",
            "  4041: Macroeconomics",
            "    #4 Meredith Alonso - F",
            "    #7 Gytis Barzdukas - A",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample09_FilterAndSort()
    {
        _fixture.ResetDatabase();
        using var context = Sample09.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample09.Program.RunDemo(context).ShouldBe(new[]
        {
            "Filtered (name contains 'a'/'b', enrolled >= 2 courses):",
            "  1: Carson Alexander",
            "  4: Gytis Barzdukas",
            "Sorted by Enrollments.Count desc, then LastName asc:",
            "  1: Carson Alexander (2 enrollments)",
            "  2: Meredith Alonso (2 enrollments)",
            "  4: Gytis Barzdukas (2 enrollments)",
            "  3: Arturo Anand (1 enrollments)",
            "  5: Yan Li (1 enrollments)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample10_CultureResolve()
    {
        _fixture.ResetDatabase();
        using var context = Sample10.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample10.Program.RunDemo(context).ShouldBe(new[]
        {
            "German (Culture.DE):",
            "  1050: Chemie",
            "  4022: Microeconomics",
            "  4041: Macroeconomics",
            "French (Culture.FR — no resources, falls back to Default):",
            "  1050: Chemistry",
            "  4022: Microeconomics",
            "  4041: Macroeconomics",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample11_JoinTo()
    {
        _fixture.ResetDatabase();
        using var context = Sample11.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample11.Program.RunDemo(context).ShouldBe(new[]
        {
            "JoinTo(...).Join — students and their enrollments:",
            "  Carson Alexander -> Chemistry",
            "  Carson Alexander -> Microeconomics",
            "  Meredith Alonso -> Chemistry",
            "  Meredith Alonso -> Macroeconomics",
            "  Arturo Anand -> Microeconomics",
            "  Gytis Barzdukas -> Chemistry",
            "  Gytis Barzdukas -> Macroeconomics",
            "  Yan Li -> Chemistry",
            "JoinTo(...).LeftGroupJoin — one row per student:",
            "  Carson Alexander: [Chemistry, Microeconomics]",
            "  Meredith Alonso: [Chemistry, Macroeconomics]",
            "  Arturo Anand: [Microeconomics]",
            "  Gytis Barzdukas: [Chemistry, Macroeconomics]",
            "  Yan Li: [Chemistry]",
            "JoinTo(...).LeftJoin(hasRight) — courses with an A-grade enrollment:",
            "  Chemistry -> Carson Alexander",
            "  Chemistry -> Gytis Barzdukas",
            "  Microeconomics -> (no A-grade enrollments)",
            "  Macroeconomics -> Gytis Barzdukas",
            "JoinTo(...).FullOuterJoin — students and A-grade enrollments:",
            "  Carson Alexander -> Chemistry",
            "  Meredith Alonso -> (no A-grade enrollment)",
            "  Arturo Anand -> (no A-grade enrollment)",
            "  Gytis Barzdukas -> Chemistry",
            "  Gytis Barzdukas -> Macroeconomics",
            "  Yan Li -> (no A-grade enrollment)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample12_Merge()
    {
        _fixture.ResetDatabase();
        using var context = Sample12.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample12.Program.RunDemo(context).ShouldBe(new[]
        {
            "Merging desired enrollments for Carson Alexander:",
            "  delete: Microeconomics grade B",
            "Merging desired enrollments for Yan Li:",
            "  update: Chemistry grade D -> B",
            "  create: Microeconomics grade C",
            "Carson Alexander now enrolled: Chemistry (A)",
            "Yan Li now enrolled: Chemistry (B), Microeconomics (C)",
            "ZipMerge — positional sync of assignment lists:",
            "  unchanged: Essay",
            "  unchanged: Lab",
            "  create: Project",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample13_ByKeyComparer()
    {
        _fixture.ResetDatabase();
        using var context = Sample13.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample13.Program.RunDemo(context).ShouldBe(new[]
        {
            "OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.LastName)):",
            "  Alexander, Carson",
            "  Alonso, Meredith",
            "  Anand, Arturo",
            "  Barzdukas, Gytis",
            "  Li, Yan",
            "OrderBy(..., ByKeyComparer.For<Student>().Key(s => s.EnrollmentDate)):",
            "  2010-09-01: Carson Alexander",
            "  2012-09-01: Meredith Alonso",
            "  2012-09-01: Gytis Barzdukas",
            "  2012-09-01: Yan Li",
            "  2013-09-01: Arturo Anand",
            "OrderByDescending(..., ByKeyComparer.For<Course>().Key(c => c.Credits)):",
            "  Macroeconomics (4 credits)",
            "  Chemistry (3 credits)",
            "  Microeconomics (3 credits)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample14_AggregateExpressions()
    {
        _fixture.ResetDatabase();
        using var context = Sample14.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample14.Program.RunDemo(context).ShouldBe(new[]
        {
            "AggregateExpressions((a, b) => a || b) over course predicates:",
            "  Carson Alexander: Chemistry (A)",
            "  Carson Alexander: Microeconomics (B)",
            "  Meredith Alonso: Chemistry (B)",
            "  Arturo Anand: Microeconomics (C)",
            "  Gytis Barzdukas: Chemistry (A)",
            "  Yan Li: Chemistry (D)",
            "AggregateExpressions((a, b) => a && b, ...) — grade A in Chemistry:",
            "  Carson Alexander: Chemistry (A)",
            "  Gytis Barzdukas: Chemistry (A)",
        });
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Sample15_AsyncEnumerable()
    {
        _fixture.ResetDatabase();
        using var context = Sample15.SchoolContext.CreateSeeded(_fixture.ConnectionString);

        Sample15.Program.RunDemo(context).ShouldBe(new[]
        {
            "AsAsyncEnumerable().Prefetch(2).SelectAsync(...) — students:",
            "  Alexander, Carson",
            "  Alonso, Meredith",
            "  Anand, Arturo",
            "  Barzdukas, Gytis",
            "  Li, Yan",
            "AsAsyncEnumerable().Batch(3) — enrollment batches:",
            "  Batch 1: 3 enrollments",
            "  Batch 2: 3 enrollments",
            "  Batch 3: 2 enrollments",
            "Parallel(...).Execute(...) — courses enriched in parallel:",
            "  Chemistry (3 credits)",
            "  Macroeconomics (4 credits)",
            "  Microeconomics (3 credits)",
        });
    }
}
