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

## Goal (implementer restatement)

Add a new package, `TimeWarp.Ramani.UseCases`, that models UML 2.5.1 chapter 18 the way
`TimeWarp.Ramani.Classes` and `TimeWarp.Ramani.Interactions` model theirs: a fluent chain
`UseCaseModel.Named(...)...Build()` produces an immutable `UseCaseModelDefinition`, `Build`
runs a `DefinitionValidator` and throws on the first error, and warnings stay on
`Diagnostics`. The package also writes the model as Pele `usecase-beta` text.

Acceptance:

1. `uml/` holds one file per type: `Actor`, `Subject`, `UseCase`, `ExtensionPoint`,
   `Include`, `Extend`, `Association`, `Generalization`.
2. A built definition does not change when the builder is used after `Build`.
3. Validator rules each have their own `UC00N` id and a failing-input test: names resolve,
   include/extend acyclic, extend points exist on the extended use case, at most one subject
   per use case, an actor is not the subject of a use case it is associated with,
   generalization acyclic, generalization within one kind, and a warning for a use case
   with no actor that no include or extend reaches.
4. `UseCaseDiagram.Emit` writes `usecase-beta` text (actors, `systemBoundary ... end`,
   `-->`, `..> : include`, `..> : extend`, `--|>`), checked against a committed fixture.
5. The ledger example (Bookkeeper, Auditor generalizing a read-only actor, subject Ledger,
   Post Journal Entry, Reverse Entry including Post, Close Period extending Post at
   "period closed") builds clean, and trace tests play it.
6. Notes record the package layout and open questions. Build, the new tests, and
   `ganda repo audit` are green.

## Checklist

- [x] Read `ClassModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [x] Write the ledger example first, as the target the DSL must express
- [x] `uml/` types for actors, subjects, use cases, extension points, include, extend, generalization
- [x] Builder and `UseCaseModelDefinition`
- [x] Validator rules with failing-input tests
- [x] Mermaid `usecase-beta` emitter with text fixtures
- [x] Traces-as-tests for the example
- [x] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Notes

- Downstream: pele 030 (use-case renderer) and a `TimeWarp.Ramani.UseCases.Pele` adapter.
  Add this task's id to pele 030 `## Depends on` once this merges.
- Related: task 001 (class DSL), pele 005 (model-only decision).
- Package layout (decided): new project `source/timewarp-ramani-usecases`, package and assembly
  `TimeWarp.Ramani.UseCases`, namespaces `TimeWarp.Ramani.UseCases` and
  `TimeWarp.Ramani.UseCases.Uml`, tests in `tests/timewarp-ramani-usecases-tests`. It depends only
  on `TimeWarp.Builder`, not on `TimeWarp.Ramani.Classes`: the subject's classifier is a name, not
  a bound class. The Mermaid emitter (`UseCaseDiagram.Emit`) lives in the package, the same as
  `SequenceDiagram` in Interactions, not in `timewarp-ramani-generators` (that emitter is for
  machines). `TimeWarp.Ramani.UseCases.Pele` waits for pele 030.
- Rules: UC001 names resolve to the right kind; UC002 include/extend acyclic; UC003 an extend names
  at least one extension point and each is declared on the extended case; UC004 at most one
  subject per use case; UC005 an actor is not the subject (subject classifier) of a use case it is
  associated with; UC006 generalization acyclic; UC007 generalization within one kind; UC008
  (warning) a use case with no actor that no include or extend reaches. A use case counts as
  reached when it is an include addition, an extend's extension, or specializes a reached use case.
- Pele `usecase-beta` has no extension point compartment and no note on an edge. The emitter writes
  a `note for <use case>` listing extension points, and a `note for <extension>` with the extend
  condition and points. Labels escape `"`, `#`, and the backtick as `#quot;`, `#35;`, `#96;`.

### Open questions

- Publish `TimeWarp.Ramani.UseCases` to nuget.org? It meets the public-package rule (only
  `TimeWarp.Builder`), but adding an id to `PublicPackagePublish.NuGetOrgPackageIds` is a release
  decision, so it ships on GitHub Packages only for now.
- Bind a class model (`BoundTo(ClassModelDefinition)`) so a subject classifier must name a declared
  class, as Interactions does for lifelines (IN009)? Left out to keep the package dependency-free.
- `UseCaseTrace.Play` orders a run as: the use case, its includes, then extends by extension point.
  Use cases have no behavior steps here, so includes and extends are not interleaved.
- Mermaid import of `usecase-beta` is a follow-up, not in this task.

