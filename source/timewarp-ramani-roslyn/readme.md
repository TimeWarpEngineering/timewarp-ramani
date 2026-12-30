# TimeWarp.Ramani.Roslyn

Static Roslyn readers for Ramani models. A host that holds a Roslyn `Compilation` can use them: an IDE extension, a dev tool built on `MSBuildWorkspace`, or a test. The reader finds every Ramani model chain in source and reads it without running the target code. Each reading reports diagnostics with source spans and converts to a Pele diagram model, or renders SVG directly.

```csharp
using TimeWarp.Ramani.Roslyn;

IReadOnlyList<RamaniModelReading> readings = RamaniModelReader.Read(compilation);
foreach (RamaniModelReading reading in readings)
{
  Console.WriteLine($"{reading.RamaniModelKind} {reading.Name} at {reading.RamaniSourceSpan}");
  foreach (RamaniReadDiagnostic diagnostic in reading.Diagnostics)
  {
    Console.WriteLine("  " + diagnostic);
  }

  if (reading.CanRender)
  {
    string svg = reading.Render().Svg;
  }
}
```

## Composed models

`RamaniModelReader.ReadUnified(compilation)` returns the same six fragment kinds in `Fragments` and one reading for each `Model.Named` chain in `Models`. Each model exposes packages, elements with owner and source location, links, diagnostics and views. Each view’s `Elements` links projected declarations to their source files. State views use the linked machine’s elements. Check each view’s `CanRender` before calling `Render()`.

The reader follows a static `ModelBuilder Contribute(ModelBuilder model)` method group passed to `Compose` across source files in the compilation. Its body must be one fluent expression on the parameter or a single return of that expression. A missing or invalid contribution disables every view. A missing machine disables its state view. Pass `MachineLinkResolution.Required` as the second argument to report absent machines as errors when reading a complete project.

## What it reads

| Chain root | Reading | Pele model |
| --- | --- | --- |
| `Machine.Named<TState, TContext>(...)` | `StateMachineReading` | `ToStateDb()`, `ToMermaid()` |
| `ClassModel.Named(...)` | `ClassModelReading` | `ToClassDb()` |
| `ObjectModel.Of(...)` | `ObjectModelReading` | `ToStateDb()` |
| `UseCaseModel.Named(...)` | `UseCaseModelReading` | `ToUseCaseModel()` |
| `Interaction.Named(...)` | `InteractionReading` | `ToSequenceDb()` |
| `PackageModel.Named(...)` | `PackageModelReading` | `ToPackageDiagram()`, `Check(observed)` |

Each reading has:
- `Name`;
- `RamaniSourceSpan` (file, 1-based start and end line and column);
- `Elements`: named Ramani builder calls in source order, each with its own span. These include references such as `Link` and `Message`. Names come from a constant string or enum member in the first argument. Refusal reasons are excluded;
- `Diagnostics`.

`HasErrors` is true when a diagnostic is an error. `CanRender` is true when the reader has a model it can draw.

## How it reads without running code

- **State machines and class models** are read by the generators' own locator, interpreter and validator, compiled into this package. Validation runs per chain. The reader allows machines outside partial classes and skips the cross-machine checks listed under Limits.
- **Use case, interaction and package chains** are replayed call by call into the run-time builders:
  - every argument is evaluated at compile time (constants, `nameof`, enum members, arrays and collection expressions);
  - configure lambdas are replayed as chains on their parameter;
  - the builders' own rules (UC, IA, PK) report as diagnostics.
- **Object models** are read from syntax, because `Instance<T>` names a record the class-model generator emits. Links are matched to the association ends of the class model that `Of(...)` is followed to.

## When source alone is not enough

A call the reader cannot evaluate becomes a diagnostic with a span. It never throws.

| Id | Severity | Meaning |
| --- | --- | --- |
| RMR001 | Warning | An argument is not a compile-time value. The call returns its own builder, so the reader skips it and reads on. `.BoundTo(Ledger())` where `Ledger()` computes its model in a block is this case. |
| RMR002 | Error | An argument is not a compile-time value, and the chain cannot go on without it (the model name, or a nested builder). |
| RMR003 | Error | A call does not bind. The compiler reports the real error. |
| RMR004 | Error | A call the static reader does not know for that builder. |
| RMR005 | Error | A configure lambda is not a chain of calls on its parameter. |
| RMR006 | Warning | An object model value or instance name is not a constant, so it is drawn as written. |
| RMR007 | Warning | An object model's class model cannot be followed, so links are drawn by role. |
| RMR008 | Warning | An object link names a role no association end has, or a target no instance has. |
| RMR009 | Error | A builder refused a call, and its message carries no rule id. |
| RMR010 | Error | The compilation lacks the contribution source. |
| RMR011 | Error | A contribution is invalid, repeated or cyclic. |
| RMR012 | Warning | A partial read lacks a linked machine. |
| RMR013 | Error | A required machine is missing. |
| RMR014 | Error | A machine’s state ids differ from its linked enumeration. |
| RMR015 | Error | A view selects multiple interactions or multiple machines. |

`BoundTo(x)` and `ObjectModel.Of(x)` follow `x` to a `ClassModel` chain through up to three parameterless methods, properties or fields whose body is one expression. These can be in another file of the same compilation.

## Limits

- Each interaction or state-machine view draws one definition. If a selection includes several, RMR015 names the view and its selections, and only that view has `CanRender` false for this reason. Split the selection into one view per definition.
- In composed models, the reader skips `ApplyProfile` and `Apply` with RMR001. Diagrams omit stereotypes. Both forms of `Operation<T>` keep their signatures, with RMR001 for skipped `Pre`, `Post` and `Guarded` calls.
- The reader skips submachine resolution, including SM017, SM018, SM021, SM025, the context comparison in SM023, the submachine-use check in SM026 and propagation of child errors through SM022.
- Object model rules (OM001 to OM009) need the generated records, so they are not run.
- Roslyn is not AOT-compatible, so neither is this package.
