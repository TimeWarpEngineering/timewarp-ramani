# Add a UML use case model DSL to Ramani

## Description

Ramani is the home for TimeWarp's UML modeling DSLs: behavioral state machines
(`TimeWarp.Ramani`, UML 2.5.1 chapter 14) and class models (`TimeWarp.Ramani.Classes`,
chapters 9 to 11, task 001). This task adds **UML 2.5.1 UseCases** (chapter 18): actors,
subjects (systems), use cases, include, extend with extension points, and actor and
use-case generalization, authored as fluent C# like `ClassModel.Named(...)`.

Why now: TimeWarp.Pele is model-only (pele task 005). The Pele use-case renderer (pele
task 030, in backlog) waits on this model. Ramani owns the model, its conformance rules,
and Mermaid export for the family; Pele owns the SVG.

Chapter 18 is small, so this task can cover it fully rather than as a spike.

## Requirements

- Fluent builder `UseCaseModel.Named("...")` producing an immutable `UseCaseModelDefinition`,
  mirroring `ClassModel.Named(...).Build()` in style, naming, immutability after `Build`,
  and conformance-test layout.
- UML types under `uml/` (one file each): `Actor`, `Subject` (the system boundary; a
  class or component name), `UseCase`, `ExtensionPoint`, `Include`, `Extend` (with
  condition and extension points), `Association` (actor to use case), `Generalization`
  (actor to actor, use case to use case).
- `DefinitionValidator` rules, one id per rule (`UC001`…), each with a failing-input test:
  include and extend edges are acyclic; an extend names extension points that exist on the
  extended use case; a use case belongs to at most one subject; an actor is not a subject
  of a use case it is associated with; generalization is acyclic and stays within one kind
  (actor to actor, use case to use case); every use case has at least one associated actor
  or is reached by include/extend (warning).
- Mermaid export: emit `usecase-beta` text (Pele's dialect: actors, systems as boundaries,
  `-->` associations, `include`/`extend` relations) following the `mermaid-emitter.cs`
  pattern in `timewarp-ramani-generators`. Mermaid import is a possible follow-up and is
  not in this task.
- Example model with traces-as-tests: the ledger (actors Bookkeeper, Auditor; subject
  Ledger; use cases Post Journal Entry, Reverse Entry which includes Post, Close Period
  which extends Post at a "period closed" extension point; Auditor generalizes to a
  read-only actor).
- Package layout decision recorded in Notes: proposed `TimeWarp.Ramani.UseCases` next to
  `TimeWarp.Ramani.Classes`. A `TimeWarp.Ramani.UseCases.Pele` adapter follows once pele
  030 lands and is not in this task.
- `ganda repo audit` passes. tw-csharp conventions throughout. Files under 500 lines.

## Checklist

- [ ] Read `ClassModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [ ] Write the ledger example first, as the target the DSL must express
- [ ] `uml/` types for actors, subjects, use cases, extension points, include, extend, generalization
- [ ] Builder and `UseCaseModelDefinition`
- [ ] Validator rules with failing-input tests
- [ ] Mermaid `usecase-beta` emitter with text fixtures
- [ ] Traces-as-tests for the example
- [ ] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Notes

- Downstream: pele 030 (use-case renderer) and a `TimeWarp.Ramani.UseCases.Pele` adapter.
  Add this task's id to pele 030 `## Depends on` once this merges.
- Related: task 001 (class DSL), pele 005 (model-only decision).
