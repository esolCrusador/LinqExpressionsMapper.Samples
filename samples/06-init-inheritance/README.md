# Sample 06 — Init inheritance (`InheritInit`)

## What it teaches

Projection composition for model hierarchies: `InheritInit(baseExpression)`
extends a child projection with the members initialized by a base
projection. Child initializations win; everything else is copied from the
base — so `CourseId` below comes from the base projection even though the
child select never mentions it.

## Run it

Prerequisite: Docker (Testcontainers PostgreSQL, seeded automatically).

```bash
dotnet run --project samples/06-init-inheritance/Sample06.csproj
```

## Expected output

```text
Base projection (Course -> CourseBaseModel):
  1050: Chemistry!
  4022: Microeconomics!
  4041: Macroeconomics!
Child projection (Course -> CourseModel via InheritInit):
  1050: Chemistry (4 enrollments)
  4022: Microeconomics (2 enrollments)
  4041: Macroeconomics (2 enrollments)
```

## Files

| File | Role |
| --- | --- |
| `Program.cs` | Demo + `CourseBaseModel` (self-selecting) and `CourseModel : CourseBaseModel` whose select is extended with `InheritInit` |
| `Data.cs` | Entities, EF Core `SchoolContext` (PostgreSQL, seeded), `SchoolHost` bootstrap |
| `Sample06.csproj` | `net10.0` exe; references the published `LinqExpressionsMapper` NuGet package |

## How it works

```mermaid
flowchart LR
    Base["Base: Course -> CourseBaseModel<br/>(CourseId, Name = Title + '!')"]
    Child["Child: Course -> CourseModel<br/>(Name = Title, EnrollmentsCount)"]
    Combined["Combined<br/>(CourseId from base, Name from child, count from child)"]
    Base -->|"InheritInit"| Combined
    Child -->|"InheritInit"| Combined
```

- `CourseModel.GetSelectExpression()` (explicit interface implementation,
  because base and child both declare `GetSelectExpression`) builds a
  minimal child initializer, then calls
  `select.InheritInit(Mapper.From<Course>().To<CourseBaseModel>().GetExpression())`.
- The rebinder merges member bindings: `CourseId` is copied from base,
  `Name` keeps the child's initialization (no `!`), `EnrollmentsCount` is
  the child's own.
- Both models are **self-selecting** (`TDest` implements
  `ISelectExpression<...>`) and public, so `Project().To<T>()` resolves
  them via the activator fallback with no explicit registration.

## Adapt it yourself

Use `InheritInit` when DTOs form a hierarchy (list item → detail) and the
detail projection should reuse the base member mapping. There's also a
cross-entity overload,
`InheritInit(entityMember, baseInit)`, for projections built from a
navigation (e.g. `CourseRes -> LocalizedCourseModel` via `r => r.Course`) —
the samples' historical `LocalizedCourseModel` used exactly that shape.

## Try breaking it

Delete the `.InheritInit(...)` call: the child section prints
`0: Chemistry (4 enrollments)` — `CourseId` is now `default(int)` because
nothing initializes it. That missing-member-to-default behavior is what
`InheritInit` exists to prevent.
