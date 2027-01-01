# TimeWarp.Ramani.DevTools

The Ramani provider for the [TimeWarp DevTools](https://timewarp.software/projects/timewarp-dev-tools/) Diagrams plugin (`TimeWarp.DevTools.Diagrams`). A DevTools host that adds the Diagrams plugin and this provider finds supported models written as single builder chains and redraws them when their files change. Models assembled in loops are outside its scope.

Dev-only. It reads source; it never builds, restores or runs the repository's code.

## Add it to a host

```csharp
using TimeWarp.DevTools.Diagrams;
using TimeWarp.Ramani.DevTools;

webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddDiagrams().AddRamaniDiagrams());
```

`AddRamaniDiagrams()` registers seven readers with `AddDiagramModelReader<T>()`. Calling it twice registers each reader once.

## What it draws

| Sidebar group (slug, order) | Chain | Reader | Drawing |
| --- | --- | --- | --- |
| State Machines (`state-machine`, 10) | `Machine.Named<TState, TContext>(...)` | `RamaniStateMachineReader` | state diagram, and its Mermaid text for Copy Mermaid |
| Class Models (`class-model`, 20) | `ClassModel.Named(...)` | `RamaniClassModelReader` | class diagram |
| Use Cases (`use-case`, 30) | `UseCaseModel.Named(...)` | `RamaniUseCaseModelReader` | use case diagram |
| Interactions (`interaction`, 40) | `Interaction.Named(...)` | `RamaniInteractionReader` | sequence diagram |
| Object Models (`object-model`, 50) | `ObjectModel.Of(...)` | `RamaniObjectModelReader` | object diagram |
| Declared Packages (`declared-package`, 60) | `PackageModel.Named(...)` | `RamaniPackageModelReader` | package diagram |
| Model Views (`model-view`, 70) | `Model.Named(...)` | `RamaniModelViewReader` | one diagram per view, named `model — view` |

The six fragment slugs and titles are the ones the Diagrams plugin used before its Ramani readers moved here (timewarp-dev-tools task 017), so entry ids stay the same. The orders start at 10, after Muundo's observed package diagram at 0.

Clicking a drawn state, class, actor, package or instance copies a reference to the call that declares it, such as `source/door-model/door-machine.cs:16 — Closed`. The Interactions fragment reader also supports clicking lifelines. Interaction model views expose only the interaction’s location, so clicking a lifeline there does nothing.

## How it reads one file

The Diagrams catalog hands a reader one `.cs` file at a time. The catalog also supplies its Roslyn project compilation when available. For class models that call `ApplyProfile`, the reader uses that compilation to resolve profiles and nested stereotype records in other files and referenced projects. Class and enumeration diagrams show non-default tags with their declared parameter names, including for positional arguments. Missing profiles and stereotypes still report CM010 and CM015.

If the project cannot resolve `ClassModel`, the reader adds its Classes assembly (its full reference set for a project with no references) while keeping the project source trees. Standalone files and other reads use only the model file, framework and Ramani references, and global usings. The reader does not search the repository for additional files. Validation runs per chain, so the reader skips checks that compare machines.

A state machine's state enum and signal types often live in another file. When a name inside a `Machine.Named` chain does not bind, the reader stubs it from the file's own syntax: the `TState` name becomes an enum of every `TState.Member` the file writes, and any other missing type becomes an empty signal class.

The six fragment readers use `Read`. The seventh calls `ReadUnified` with partial machine resolution. Each view draws its selected classes, packages, use cases, interaction or linked state machine with the existing Pele writer. A missing machine leaves its view without an SVG and reports a warning. Other views still draw. If a `Compose` target is unavailable, every view reports the error without drawing a partial model. If no view is visible, the model entry shows any errors or warnings, including a skipped view with a nonconstant name.

## Diagnostics

A model that does not read or does not validate is a reading with error diagnostics and no drawing. The page keeps the last good drawing, dimmed, under the diagnostics. Nothing throws.

- Compiler syntax errors inside the chain keep the compiler's text: `CS1525: Invalid expression term ')'`.
- Ramani's rules and the static reader's own findings are prefixed `Ramani: `: `Ramani: SM003: ...`, `Ramani: CM004: ...`, `Ramani: RMR002: ...`.
- A `...Build()` chain whose root call does not bind is still listed, with the compiler's errors and `Ramani: this Machine.Named chain does not read, so it has no drawing.`
