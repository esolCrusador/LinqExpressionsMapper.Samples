# Sample 05 — Register all (`IMultipleMappings`)

## What it teaches

One container class can provide many mappings at once. Mark it
`IMultipleMappings`, implement as many select/properties contracts as you
like, and a single `Mapper.RegisterAll(instance)` registers all of them —
call sites then use plain `Project().To<T>()` / `Mapper.From(...).To<T>()`.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/05-register-all/Sample05.csproj
```

## Expected output

```text
Students with courses (ISelectExpression<Student, StudentModel>):
  1: Carson Alexander -> Chemistry, Microeconomics
  2: Meredith Alonso -> Chemistry, Macroeconomics
  3: Arturo Anand -> Microeconomics
  4: Gytis Barzdukas -> Chemistry, Macroeconomics
  5: Yan Li -> Chemistry
Model -> entity mapping (IPropertiesMapper<CourseModel, Course>):
  4022: Microeconomics (revised)
Enrollments (ISelectDynamicExpression<Enrollment, EnrollmentModel>):
  1: A
  2: B
  3: B
  4: F
  5: C
  6: A
  7: A
  8: D
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo + `AllMappers` container (student select with nested courses, course select, reverse properties mapper, dynamic enrollment select) |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample05.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

```mermaid
flowchart LR
    subgraph AllMappers[AllMappers : IMultipleMappings]
        A["ISelectExpression&lt;Student, StudentModel&gt;"]
        B["ISelectExpression&lt;Course, CourseModel&gt;"]
        C["IPropertiesMapper&lt;CourseModel, Course&gt;"]
        D["ISelectDynamicExpression&lt;Enrollment, EnrollmentModel&gt;"]
    end
    A -->|"RegisterAll"| Cache["Mapper cache"]
    B -->|"RegisterAll"| Cache
    C -->|"RegisterAll"| Cache
    D -->|"RegisterAll (factory)"| Cache
    Cache -->|"Project().To&lt;T&gt;()"| Out["Call sites"]
```

- `RegisterAll` walks the object's interface map (reflection) and registers
  every mapping contract it finds; dynamic selects are stored as factories.
- Several contracts share the `GetSelectExpression()` signature, so all but
  one are implemented **explicitly** (`ISelectExpression<Course, CourseModel>.GetSelectExpression()`)
  — the interface map still finds them.
- The student projection composes the course projection from the same
  container via `Mapper.From<Course>().To<CourseModel>().Using<AllMappers>()`.
- Passing an `IMultipleMappings` instance to plain `Mapper.Register` also
  registers everything (the check happens inside `Register`).

## Adapt it yourself

This is the "feature module" pattern: one `XxxMappers` class per feature
area, registered once at composition-root time. Keep container classes
stateless (factory methods may be invoked on the registered instance) and
prefer explicit interface implementations when the same pair-shape repeats.

## Try breaking it

Remove `CourseModel`'s explicit select implementation from `AllMappers`:
the student projection's `Using<AllMappers>()` call no longer compiles
(`AllMappers` no longer satisfies `ISelectExpression<Course, CourseModel>`),
showing that `Using<T>` is constrained to containers that truly provide
that pair's projection.
