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
   Following the `mermaid-emitter.cs` pattern, every emitted id is one Pele's usecase lexer
   reads as an identifier: the builder refuses an actor, subject, or use case named for a
   usecase-beta keyword (`end`, `note`, `class`, `include`, ...). (Added in the round-1 fix
   pass, review M1.)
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

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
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


## Results

New package `TimeWarp.Ramani.UseCases` (`source/timewarp-ramani-usecases`, 19 files, largest 255
lines) and test project `tests/timewarp-ramani-usecases-tests` (41 tests), both added to
`timewarp-ramani.slnx`. Readme package table and glossary (Use case model, Subject, Extension
point; UML chapter 18) updated.

- Builder: `UseCaseModel.Named(...)` with `Actor`, `Subject`, `UseCase(...).In(...).ExtensionPoint(...).Done()`,
  `Associate`, `Include`, `Extend`, `Generalize`, `Build`. Names are identifiers in one id space.
- `DefinitionValidator`: UC001 to UC008 (see Notes). Each rule has a failing-input test under
  `tests/timewarp-ramani-usecases-tests/conformance/`.
- `UseCaseDiagram.Emit`: Pele `usecase-beta` text, fixture `fixtures/ledger.mmd`.
- `UseCaseTrace.Available` and `UseCaseTrace.Play`: trace tests in `traces/ledger.traces.cs`.
- Example: `examples/ledger-use-cases.cs`. It adds a View Ledger use case so the read-only actor
  (and the Auditor through generalization) has something to start.

### Gates

- `./bin/dev build`: pass (only the existing RS1041 and CM004 warnings in other projects).
- Test files are not standalone runfiles (no `#if !JARIBU_MULTI` guard; the project defines
  `JARIBU_MULTI`), and `./bin/dev test` takes no file arguments, so CI runs them. I ran the built
  test project binary alone, `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests`:
  41/41 passed. Per file:
  - `builder/immutability.cs`: pass
  - `builder/names.cs`: pass
  - `conformance/references.cs`: pass (first run failed: a generalization to a subject was not UC001; fixed in `definition-validator.cs`)
  - `conformance/include-extend-cycles.cs`: pass
  - `conformance/extension-points.cs`: pass
  - `conformance/subjects.cs`: pass
  - `conformance/generalization.cs`: pass
  - `conformance/reach.cs`: pass
  - `mermaid/use-case-diagram.cs`: pass
  - `traces/ledger.traces.cs`: pass
- `ganda repo audit`: passed with 2 advisory warnings: `glossary-stale` (the new terms were in
  untracked files before commit) and `vscode-window-icon` (existing; fixed with
  `ganda repo audit --fix --checks vscode-window-icon`, which writes the ignored
  `.vscode/settings.json`). Rerun after the fix and commit: passes all audit checks.
- One-off, not committed: the upstream Pele 1.13.0 `parseUsecase` (`/tmp/pele-1.13.0`, run with
  bun) parsed `fixtures/ledger.mmd` and the three inline expected texts. It read the actors,
  boundary members, association, include, extend, and generalization edges, and notes as intended.

### Fix pass, review round 1

- M1: `UseCaseModelBuilder.ClaimName` now refuses an actor, subject, or use case name that is a
  usecase-beta keyword in Pele 1.13.0's usecase lexer (`accDescr`, `accTitle`, `actor`, `BT`,
  `class`, `classDef`, `direction`, `end`, `false`, `for`, `json`, `LR`, `note`, `RL`, `style`,
  `systemBoundary`, `TB`, `TD`, `true` by case; `include` and `extend` without regard to case).
  Extension-point names are note text, not ids, and are not checked. New test
  `Names_Given_.NameThatIsADiagramKeyword_Should_Throw` (`Actor("end")`, `UseCase("note")`,
  `Subject("class")`, `Actor("include")`, `UseCase("Extend")` throw; `End` and `Note` build).
- M2: `documentation/developer/guides/releasing.md` lists `TimeWarp.Ramani.UseCases` (GitHub
  Packages) in the package list, says why it is not on nuget.org (not in
  `PublicPackagePublish.NuGetOrgPackageIds`, though it depends only on `TimeWarp.Builder`), and
  adds it to the consumer setup sentences.
- Gates:
  - `./bin/dev build`: pass, 0 errors.
  - `builder/names.cs` (not a standalone runfile; the project defines `JARIBU_MULTI`): ran the
    built test binary `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests`:
    total 42, failed 0.
  - `ganda repo audit`: pass ("Repository passes all audit checks").

### Review disposition

Round 1 (general, effort 3) raised M1 (bug: a usecase-beta keyword used as an actor, subject, or use case name) and M2 (suggestion: the releasing guide omitted `TimeWarp.Ramani.UseCases`). The fix pass in `b518f98` addressed both. Round 2 (general, effort 1) reviewed that delta only and raised nothing new. Final counts: 1 bug fixed, 1 suggestion fixed, 0 nits, 0 open, 0 wontfix. **Disposition: clean.** No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

```bash
./bin/dev build
./tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests
cat tests/timewarp-ramani-usecases-tests/fixtures/ledger.mmd
```

The run includes `NameThatIsADiagramKeyword_Should_Throw` (review M1).

Expect: the build succeeds; the test run reports `total: 42, failed: 0`; the fixture starts with
`usecase-beta`, has a `systemBoundary Ledger ... end` block with the four ledger use cases,
`ReverseEntry ..> : include PostJournalEntry`, `ClosePeriod ..> : extend PostJournalEntry`, and
`Auditor --|> ReadOnlyUser`.

## Session

- 2026-11-25 implementer (claude-opus-5-5): implemented the package, tests, and docs on the task
  branch. Follow-up after merge: add 019 to pele 030 `## Depends on`.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f1321a4b-f4d2-44be-9916-3893ec4e4147, max-turns 500, Done — 2026-11-24T18:27:13Z
- 2026-11-25 review round 1, general, effort 3 (grok, session 01a20ecf-fd9f-75a0-90a4-a28166ccdf30, turn cap 200). Open findings M1 (bug) and M2 (suggestion) in `review/round-1/merged.md`. Disposition waits on the fix pass.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a20ecf-fd9f-75a0-90a4-a28166ccdf30, max-turns 200, artifacts general.md, merged.md — 2026-11-24T18:42:05Z
- 2026-11-25 implementer (claude-opus-5-5): round-1 fix pass. Fixed M1 (keyword names refused
  in the builder, new test) and M2 (releasing guide lists UseCases). See `### Fix pass, review round 1`.
- 2026-11-25 review round 2, general, effort 1 (grok, session 01a20edf-ab5e-7b92-8f1a-842390f83864, turn cap 80). Re-verified M1 and M2 as fixed on `b518f98`. No new findings. Disposition: clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a20edf-ab5e-7b92-8f1a-842390f83864, max-turns 80, artifacts round-2/general.md, round-2/merged.md, disposition.md — 2026-11-25

## Learnings

- Misread: the restatement's acceptance item 4 checks fixture shape (actors, `systemBoundary`, `-->`, include, extend, `--|>`) and drops the task's "following the `mermaid-emitter.cs` pattern". That pattern is what keeps a diagram keyword from being used as an id. The implementation follows the fixture and emits keyword ids that Pele's usecase lexer rejects (review M1).
