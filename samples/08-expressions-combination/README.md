# Sample 08 — Expressions combination (building one big projection)

## What it teaches

The original composition style: start from empty initializers and extend
them step by step — `InheritInit` for base members, `AddMemberInit` for a
nested student and for an enum-to-string `GradeString`, then
`AddMemberInit` again for the enrollments collection. One composed
expression tree goes to EF Core and comes back as a single query.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/08-expressions-combination/Sample08.csproj
```

## Expected output

```text
Courses with enrollments (composed expression):
  1050: Chemistry
    #1 Carson Alexander - A
    #3 Meredith Alonso - B
    #6 Gytis Barzdukas - A
    #8 Yan Li - D
  4022: Microeconomics
    #2 Carson Alexander - B
    #5 Arturo Anand - C
  4041: Macroeconomics
    #4 Meredith Alonso - F
    #7 Gytis Barzdukas - A
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo: composes `enrollmentWithStudentsSelect` and `courseFullSelect` from parts, executes one `Select` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample08.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

```mermaid
flowchart LR
    EB["enrollmentSelect<br/>(id, grade)"] -->|"InheritInit"| EWS["enrollmentWithStudentsSelect"]
    SS["studentSelect"] -->|"AddMemberInit(Student)"| EWS
    ES["enum-to-string expression<br/>(Grade? -> string)"] -->|"AddMemberInit(GradeString)"| EWS
    CB["courseSelect"] -->|"InheritInit"| CFS["courseFullSelect"]
    EWS -->|"AddMemberInit(Enrollments)"| CFS
    CFS -->|"one Select"| SQL["EF Core → PostgreSQL"]
```

- `GetEnumToStringExpression<Grade?>(g => g.ToString())` builds a
  condition-chain expression (`CASE WHEN grade = …`) — `ToString()` never
  appears in the tree, so the provider translates it. Null grades render
  as `null` by default.
- Starting from `new CourseEnrollmentModel()` and extending it is the
  historical pattern from the 2015 samples; samples 05/07 show the same
  composition inside registered mapper classes, which is usually cleaner.
- `Program.RunDemo` executes exactly one query:
  `context.Courses.Select(courseFullSelect)`.

## Adapt it yourself

Compose projections in the layer that owns the shape (usually a mapper
class, sample 07) rather than at the call site. Reuse the composed
expression across queries — it is just an
`Expression<Func<Course, CourseFullModel>>` and can be `Where`-filtered,
ordered or further extended with `InheritInit`/`AddMemberInit` elsewhere.

## Try breaking it

Remove the `AddMemberInit` for `GradeString`: the output lines end with
`- ` (empty) because `GradeString` stays `string.Empty` — then re-add it
with `EnumExpressionExtensions.GetEnumToStringExpression<Grade?>(g => g.ToString(), nullEnumString: "not graded")`
and ungraded rows (none in the seed — add one enrollment with
`Grade = null` to `Data.cs`) would render the custom null text.
