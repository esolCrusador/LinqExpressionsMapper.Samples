# Sample 07 — Member init (`AddMemberInit`)

## What it teaches

`AddMemberInit(sourceMember, member, memberInit)` extends an existing
projection with one more initialized member, projected from a source member
expression. Here `PositiveGradedCourses` is filled by projecting the
**filtered** navigation (`Enrollments.Where(Grade <= C)`) through the
registered `Course → CourseModel` projection — one `Select` in SQL, no
client-side filtering.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/07-member-init/Sample07.csproj
```

## Expected output

```text
Students with positively graded courses (Grade <= C):
  1: Carson Alexander -> Chemistry, Microeconomics
  2: Meredith Alonso -> Chemistry
  3: Arturo Anand -> Microeconomics
  4: Gytis Barzdukas -> Chemistry, Macroeconomics
  5: Yan Li -> (none)
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo + `StudentWithCoursesMapper` (base select extended with `AddMemberInit`) and self-selecting `CourseModel` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample07.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

```mermaid
flowchart LR
    S["Student select<br/>(StudentId, FullName)"]
    F["sourceMember: Enrollments<br/>.Where(Grade &lt;= C).Select(Course)"]
    P["memberInit: Course -> CourseModel<br/>(from Mapper cache)"]
    M["member: PositiveGradedCourses"]
    S -->|"AddMemberInit"| Result["Combined projection"]
    F --> Result
    P --> Result
    M --> Result
```

- `CourseModel` is self-selecting, so
  `Mapper.From<Course>().To<CourseModel>().GetExpression()` resolves it
  without registration; the student mapper is registered explicitly.
- The enumerable overload matches source/member collections element-wise:
  filtered `Course` entities in, `CourseModel` items out. EF Core
  translates the filter into the subquery — Meredith's `F` in
  Macroeconomics and Yan's `D` in Chemistry are excluded in SQL.
- `Grade <= Grade.C` uses enum ordering (`A=0, B=1, C=2, …`); nullable
  grades compare as `NULL`, which is not `<= C`, so ungraded enrollments
  are excluded too.

## Adapt it yourself

`AddMemberInit` has three shapes: single→single, enumerable→enumerable
(this sample), and same-source member-only,
`select.AddMemberInit(m => m.TopCourse, memberInit)` for projections from
the root entity itself. `ResolveMemberInit(...)` convenience overloads
pull `memberInit` from the Mapper cache for self-selecting member types
(including culture-parameterized ones).

## Try breaking it

Replace the source member
`s => s.Enrollments.Where(e => e.Grade <= Grade.C).Select(e => e.Course)`
with the unfiltered `s => s.Enrollments.Select(e => e.Course)`: Yan now
shows `Chemistry` and Meredith gains `Macroeconomics` — proving the
filter lives in the source-member expression, not in the member
projection, and that you can change either independently.
