# Remove the TWA0023, TWA0053, TWA0054 opt-out and fix the repo under TimeWarp.SourceGenerators 1.0.0-beta.21

## Description

Task 040 takes `TimeWarp.SourceGenerators` 1.0.0-beta.21 and switches TWA0023, TWA0053 and
TWA0054 off in `.editorconfig` so the repo can merge and release. This task removes those three
lines and fixes what the rules then report.

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

One known conflict to settle here, seen in timewarp-mediator: a shipped project that keeps
CS1591 on needs an XML doc comment on every public member, and TWA0053 reports those comments.
timewarp-architecture and timewarp-terminal silence CS1591 on every project, so XML docs are
not required there. Follow that unless this repo has a reason to keep them, and say which way
it went in `## Results`.

The same cleanup in timewarp-nuru is task 610.

## Depends on

- 040

## Goal (implementer restatement)

Turn TWA0023, TWA0053 and TWA0054 back on at their default severity by deleting the three
`.editorconfig` opt-out lines task 040 added, and make the repo build clean under them by fixing
code, not by suppressing it (no pragma, no NoWarn, no `[TypeStemIdentifier]` hatch).

Acceptance:

- The three opt-out lines are gone from `.editorconfig` and their three entries are gone from
  `.timewarp/suppression-baseline.json`.
- `./bin/dev build` reports zero TWA0023, TWA0053 and TWA0054 across the solution, and
  `tools/dev-cli` (compiled by CI from the runfile) is clean too.
- Comment text that carries a rule, a constraint or a reason survives in a Purpose or Design
  region; the dated text TWA0054 reports leaves region text.
- The CS1591 decision is recorded below.
- Every public name a shipped package changes is listed below, and persisted JSON keeps its wire
  names.
- The test suites still pass, including generator snapshots.

## Checklist

- [x] The three `dotnet_diagnostic.TWA00xx.severity = none` lines that name this task are gone from `.editorconfig`
- [x] The `TWA0023`, `TWA0053` and `TWA0054` entries under `.editorconfig` are gone from `.timewarp/suppression-baseline.json`
- [x] The build is clean under TWA0023, TWA0053 and TWA0054 at their default severity
- [x] The CS1591 choice for shipped projects is made and recorded in `## Results`
- [x] No public API name changes in a shipped package, or each one is listed in `## Results`
- [ ] `ganda repo audit` passes (the walk's host audit step runs it on the pushed head)

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7f7af6ed-7b74-417c-8434-2f301c3bfe5f, max-turns 500, Done — 2026-12-08T23:39:51Z
- Review oracle round 1: claude (vendor anthropic, model claude-opus-5-5), effort 3, roster general, max-turns 200 — 2026-12-09; 3 open findings (M1, M2 suggestion; M3 nit), fix pass requested
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f71f9b2a-1f64-4148-bc56-febc85a30443, max-turns 200, artifacts general.md, merged.md — 2026-12-09T01:24:57Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ef1f92b5-8f46-490c-8685-8c6a46de8dd7, max-turns 500, Done — 2026-12-09T01:30:56Z
- Review oracle round 2: claude (vendor anthropic, model claude-opus-5-5), effort 2, roster general, max-turns 120 — 2026-12-09; M1–M3 fixed, 1 new open nit (M4), fix pass requested
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0ba66f82-d593-4406-9f45-404636f0db02, max-turns 500, Done — 2026-12-09T01:34:44Z
- Review oracle round 3: claude (vendor anthropic, model claude-opus-5-5), effort 1, roster general, max-turns 80 — 2026-12-09; M4 fixed, no new findings, disposition clean

## Learnings

- Restatement mismatch: the original task asks to fix what TWA0054 reports. The Goal restatement
  broadened that to "dated text (task ids, since/until dates) leaves region text", and Results then
  claimed parenthesized task ids were removed. TWA0054 does not flag bare or `(task NNN)` ids, so
  about 126 comment lines still carry them (review round 1 M2). Restate a rule-driven goal as "what
  the rule reports" unless the task asks for more.

## Results

TimeWarp.SourceGenerators 1.0.0-beta.21's TWA0023, TWA0053 and TWA0054 are back on at their default
severity: the three `.editorconfig` opt-out lines and their suppression-baseline entries are gone,
and the solution and `tools/dev-cli` build with zero diagnostics from those rules. TWA0053: about
4,400 comments outside a context region were moved into the file's `#region Design` under the
name of the member they described (UML citations, rules and reasons kept), or deleted when they
were XML `param`/`returns` tags, short restatements, banners or commented-out code. TWA0054:
the dated text the rule reports (since/until dates) left region text, and so did every parenthetical
that held only a task id (`(task 008)`, `(060-003)`). Task ids that carry a reference inside a longer
parenthetical or sentence (`(060-004 decision)`, `060-007 review M9`, `Task 012:`) were moved
verbatim from the old comments and stay; TWA0054 does not report them. TWA0023: about 4,100 identifiers
were renamed to end with their type stem by a Roslyn rename over the whole solution (locals,
parameters, fields, properties, record positional parameters, and the interface implementations
and overrides that follow them). The generator emits the renamed `IRestorableMachine` members
(`MachineConfiguration`, `MachineStepObserver`) and declares `OnUnhandled` with the state
parameter named after the state type, so a hand-written `OnUnhandled` that satisfies TWA0023
matches the partial declaration. Journal JSON keeps its wire names (`signal`,
`activeConfiguration`, `outcome`, `configuration`) through `JsonPropertyName`. Every Design-region member label names the
member as it is after the rename, and in-text member references in comments follow the new names.
Generator
snapshots and the example machines' definition hashes changed with the renamed behavior text and
were re-verified. This is a breaking rename of public API in the beta packages; the full list is
below.

### How to validate

Smoke:

- `./bin/dev build` from a clean `obj/Release` and `bin/Release`.
- Run each test project (CI runs `./bin/dev test`).
- `grep -rn "TWA0023\|TWA0053\|TWA0054" .editorconfig .timewarp/suppression-baseline.json`

Expect:

- Build: 0 errors, no TWA0023, TWA0053 or TWA0054 warnings. The remaining 454 TW0007 and 2 CM004
  warnings were there before this change.
- Tests: every project passes.
- The grep prints nothing.

### Gates

- `./bin/dev build` (after deleting every `source/*/obj/Release`, `bin/Release` and the same under
  `tests/` and `samples/`): Build completed successfully, 0 errors, 0 TWA0023/TWA0053/TWA0054.
- `dotnet build tools/dev-cli/dev.cs`-equivalent compile of the dev CLI (through a temporary
  converted project, then removed): 0 warnings. `dotnet run --file tools/dev-cli/dev.cs -- self-install`: installed.
- Test files: the edited test files are not standalone runfiles (no `#if !JARIBU_MULTI` guard;
  the test projects define `JARIBU_MULTI`), and `./bin/dev test` takes no file argument. Because the
  generator output changed, each built test project was run once:
  - `tests/timewarp-ramani-tests`: 575 total, 0 failed
  - `tests/timewarp-ramani-taratibu-tests`: 32 total, 0 failed
  - `tests/timewarp-ramani-classes-tests`: 126 total, 0 failed
  - `tests/timewarp-ramani-interactions-tests`: 35 total, 0 failed
  - `tests/timewarp-ramani-packages-tests`: 39 total, 0 failed
  - `tests/timewarp-ramani-pele-tests`: 36 total, 0 failed
  - `tests/timewarp-ramani-usecases-tests`: 45 total, 0 failed
- `./bin/dev deps check`: not run, no package reference changed.
- Fix pass for review round 1 (comment text only):
  - `./bin/dev build`: Build completed successfully, 0 errors, 0 TWA0023/TWA0053/TWA0054.
  - `tests/timewarp-ramani-tests` (built runner, covers the core, generator and the edited example
    and trace files): 575 total, 0 failed
  - `tests/timewarp-ramani-classes-tests` (edited `class-model-generator-driver.cs`): 126 total,
    0 failed
  - Label check: a loop over the Design regions of every changed `.cs` file that lists each
    `// Name:` label naming no declaration in the file prints only `machine-validator.cs: Hierarchy`
    and `dev.cs: Usage`, both section headings.
- Fix pass for review round 2 (comment text only, M4 and six lines with the same defect):
  - `./bin/dev build`: Build completed successfully, 0 errors, 0 TWA0023/TWA0053/TWA0054.
  - `tests/timewarp-ramani-tests/generator/ramani-generator.exhaustive-diagnostics.cs` and
    `tests/timewarp-ramani-tests/uml-conformance/machine-refusal.cs`: not standalone runfiles (no
    `#if !JARIBU_MULTI` guard) and `./bin/dev test` takes no file argument, so the built
    `tests/timewarp-ramani-tests` runner (covers both files and the edited core and generator
    files) was run: 575 total, 0 failed.
  - Punctuation check: `grep -rnE "^\s*//\s*[.,;:)]" source tests --include=*.cs` prints nothing.

### CS1591

No project in this repo sets `GenerateDocumentationFile` (only `tools/dev-cli` sets it, to
`false`), so CS1591 never fires and the packages ship no XML documentation file. This follows
timewarp-architecture and timewarp-terminal: XML doc comments are not required, and TWA0053 removes
them. Text from a type's or member's `<summary>`/`<remarks>` that states a rule or a reason (six
words or more) moved into the file's Design region under the member name; `param`, `returns`,
`typeparam` and `exception` tags were dropped.

### Notes

- Two documentation pages named renamed members and were updated:
  `documentation/refusals-and-exhaustiveness.md` (`MachineStep.MachineStepOutcome`) and
  `documentation/trace-coverage.md` (`MachineStepObserver`).
- Downstream: timewarp-ganda reads `IRestorableMachine.Configuration`, `MachineStep.Outcome` and
  other renamed members, so its next TimeWarp.Ramani bump needs the same renames. Durable journals
  still read, because the wire names did not change. A machine whose behavior text changes gets a
  new `DefinitionHash`, as before.

### Public API renames

Shipped packages only.


#### Properties, fields and record positional parameters

##### TimeWarp.Ramani

- `source/timewarp-ramani/i-restorable-machine.cs` property: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/i-restorable-machine.cs` property: `StepObserver` -> `MachineStepObserver`
- `source/timewarp-ramani/ignored-signal.cs` record-param: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/machine-configuration-not-valid-exception.cs` property: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/machine-configuration.cs` property: `Empty` -> `EmptyMachineConfiguration`
- `source/timewarp-ramani/machine-snapshot.cs` record-param: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/machine-step.cs` record-param: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/machine-step.cs` record-param: `Outcome` -> `MachineStepOutcome`
- `source/timewarp-ramani/machine-submachine-slot.cs` property: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/refused-signal.cs` record-param: `Configuration` -> `MachineConfiguration`
- `source/timewarp-ramani/state-machine-definition.cs` property: `RefuseOthers` -> `RefuseOthersDelegate`
- `source/timewarp-ramani/state-refusal.cs` property: `ReasonFactory` -> `ReasonFactoryDelegate`
- `source/timewarp-ramani/trace-coverage-step.cs` record-param: `Before` -> `BeforeMachineConfiguration`
- `source/timewarp-ramani/trace-coverage-step.cs` record-param: `Step` -> `MachineStep`
- `source/timewarp-ramani/trace-coverage.cs` property: `Definition` -> `StateMachineDefinition`
- `source/timewarp-ramani/uml/connection-point-reference.cs` property: `Guard` -> `GuardDelegate`
- `source/timewarp-ramani/uml/connection-point-reference.cs` property: `Kind` -> `PseudostateKind`
- `source/timewarp-ramani/uml/connection-point-reference.cs` property: `Owner` -> `OwnerState`
- `source/timewarp-ramani/uml/constraint.cs` property: `Specification` -> `SpecificationDelegate`
- `source/timewarp-ramani/uml/pseudostate.cs` property: `Kind` -> `PseudostateKind`
- `source/timewarp-ramani/uml/region.cs` property: `History` -> `HistoryPseudostate`
- `source/timewarp-ramani/uml/region.cs` property: `Initial` -> `InitialPseudostate`
- `source/timewarp-ramani/uml/state.cs` property: `DoActivity` -> `DoActivityDelegate`
- `source/timewarp-ramani/uml/state.cs` property: `Entry` -> `EntryDelegate`
- `source/timewarp-ramani/uml/state.cs` property: `Exit` -> `ExitDelegate`
- `source/timewarp-ramani/uml/state.cs` property: `Id` -> `IdEnum`
- `source/timewarp-ramani/uml/state.cs` property: `RefuseOthers` -> `RefuseOthersDelegate`
- `source/timewarp-ramani/uml/state.cs` property: `Submachine` -> `SubmachineType`
- `source/timewarp-ramani/uml/transition.cs` property: `Effect` -> `EffectDelegate`
- `source/timewarp-ramani/uml/transition.cs` property: `Guard` -> `GuardConstraint`
- `source/timewarp-ramani/uml/transition.cs` property: `Kind` -> `TransitionKind`
- `source/timewarp-ramani/uml/transition.cs` property: `Source` -> `SourceVertex`
- `source/timewarp-ramani/uml/transition.cs` property: `Target` -> `TargetVertex`
- `source/timewarp-ramani/uml/vertex.cs` property: `Container` -> `ContainerRegion`

##### TimeWarp.Ramani.Classes

- `source/timewarp-ramani-classes/conformance-diagnostic.cs` record-param: `Severity` -> `ConformanceSeverity`
- `source/timewarp-ramani-classes/contract-violation-exception.cs` property: `Kind` -> `ConditionKind`
- `source/timewarp-ramani-classes/object-model-definition.cs` property: `ClassModel` -> `ClassModelDefinition`
- `source/timewarp-ramani-classes/uml/association.cs` property: `End1` -> `End1AssociationEnd`
- `source/timewarp-ramani-classes/uml/association.cs` property: `End2` -> `End2AssociationEnd`
- `source/timewarp-ramani-classes/uml/association.cs` property: `Kind` -> `AggregationKind`
- `source/timewarp-ramani-classes/uml/operation-condition.cs` property: `Kind` -> `ConditionKind`

##### TimeWarp.Ramani.Interactions

- `source/timewarp-ramani-interactions/conformance-diagnostic.cs` record-param: `Severity` -> `ConformanceSeverity`
- `source/timewarp-ramani-interactions/interaction-definition.cs` property: `ClassModel` -> `ClassModelDefinition`
- `source/timewarp-ramani-interactions/uml/combined-fragment.cs` property: `Operator` -> `InteractionOperator`
- `source/timewarp-ramani-interactions/uml/message-occurrence.cs` property: `Kind` -> `OccurrenceKind`
- `source/timewarp-ramani-interactions/uml/message.cs` property: `Kind` -> `MessageKind`
- `source/timewarp-ramani-interactions/uml/message.cs` property: `Sort` -> `MessageSort`

##### TimeWarp.Ramani.Packages

- `source/timewarp-ramani-packages/conformance-diagnostic.cs` record-param: `Severity` -> `ConformanceSeverity`
- `source/timewarp-ramani-packages/observed-dependency.cs` record-param: `Kind` -> `ObservedDependencyKind`
- `source/timewarp-ramani-packages/uml/package-import.cs` property: `Visibility` -> `PackageImportVisibility`

##### TimeWarp.Ramani.Taratibu

- `source/timewarp-ramani-taratibu/machine-journal-options.cs` property: `SignalPayloadOptions` -> `SignalPayloadJsonSerializerOptions`
- `source/timewarp-ramani-taratibu/machine-journal-row.cs` record-param: `Entry` -> `JournalEntry`
- `source/timewarp-ramani-taratibu/machine-journal-row.cs` record-param: `Result` -> `MachineStepResult`
- `source/timewarp-ramani-taratibu/machine-step-result.cs` record-param: `ActiveConfiguration` -> `ActiveMachineConfiguration`
- `source/timewarp-ramani-taratibu/machine-step-result.cs` record-param: `Outcome` -> `MachineStepOutcome`
- `source/timewarp-ramani-taratibu/machine-step-result.cs` record-param: `Signal` -> `SignalRecord`

##### TimeWarp.Ramani.UseCases

- `source/timewarp-ramani-usecases/conformance-diagnostic.cs` record-param: `Severity` -> `ConformanceSeverity`

#### Generated machine members

- Every generated machine: `Configuration` -> `MachineConfiguration` and `StepObserver` -> `MachineStepObserver` (the `IRestorableMachine<TContext>` members).
- `partial void OnUnhandled(ISignal signal, TState state)` is now declared with the parameter named after the state type, in camel case (`TaskPhase taskPhase`).

#### Method and constructor parameters

A parameter rename breaks only a caller that passes that argument by name.

##### TimeWarp.Ramani

- `source/timewarp-ramani/i-machine-step-observer.cs`: `step` -> `machineStep`
- `source/timewarp-ramani/i-restorable-machine.cs`: `snapshot` -> `machineSnapshot`
- `source/timewarp-ramani/machine-configuration-not-valid-exception.cs`: `configuration` -> `machineConfiguration`
- `source/timewarp-ramani/machine-mailbox.cs`: `end` -> `endSignal`
- `source/timewarp-ramani/machine-mailbox.cs`: `hostCancellation` -> `hostCancellationToken`
- `source/timewarp-ramani/machine-submachine-slot.cs`: `configuration` -> `machineConfiguration`
- `source/timewarp-ramani/state-builder.cs`: `kind` -> `historyKind`
- `source/timewarp-ramani/trace-coverage.cs`: `before` -> `beforeMachineConfiguration`
- `source/timewarp-ramani/trace-coverage.cs`: `definition` -> `stateMachineDefinition`
- `source/timewarp-ramani/trace-coverage.cs`: `machine` -> `restorableMachine`
- `source/timewarp-ramani/trace-coverage.cs`: `step` -> `machineStep`

##### TimeWarp.Ramani.Classes

- `source/timewarp-ramani-classes/contract-violation-exception.cs`: `kind` -> `conditionKind`
- `source/timewarp-ramani-classes/definition-validator.cs`: `definition` -> `classModelDefinition`
- `source/timewarp-ramani-classes/i-model-record.cs`: `reader` -> `instanceReader`
- `source/timewarp-ramani-classes/object-model-validator.cs`: `definition` -> `objectModelDefinition`
- `source/timewarp-ramani-classes/object-model.cs`: `classModel` -> `classModelDefinition`

##### TimeWarp.Ramani.Classes.Pele

- `source/timewarp-ramani-classes-pele/ramani-class-diagram.cs`: `definition` -> `classModelDefinition`
- `source/timewarp-ramani-classes-pele/ramani-class-diagram.cs`: `options` -> `classDiagramOptions`
- `source/timewarp-ramani-classes-pele/ramani-object-diagram.cs`: `definition` -> `objectModelDefinition`
- `source/timewarp-ramani-classes-pele/ramani-object-diagram.cs`: `options` -> `objectDiagramOptions`

##### TimeWarp.Ramani.Interactions

- `source/timewarp-ramani-interactions/definition-validator.cs`: `definition` -> `interactionDefinition`
- `source/timewarp-ramani-interactions/interaction-builder.cs`: `classModel` -> `classModelDefinition`
- `source/timewarp-ramani-interactions/interaction-builder.fragments.cs`: `operator` -> `interactionOperator`
- `source/timewarp-ramani-interactions/interaction-trace.cs`: `definition` -> `interactionDefinition`
- `source/timewarp-ramani-interactions/interaction-trace.cs`: `scenario` -> `traceScenario`
- `source/timewarp-ramani-interactions/operand-builder.cs`: `operator` -> `interactionOperator`
- `source/timewarp-ramani-interactions/sequence-diagram.cs`: `definition` -> `interactionDefinition`

##### TimeWarp.Ramani.Interactions.Pele

- `source/timewarp-ramani-interactions-pele/ramani-sequence-diagram.cs`: `definition` -> `interactionDefinition`
- `source/timewarp-ramani-interactions-pele/ramani-sequence-diagram.cs`: `options` -> `sequenceDiagramOptions`

##### TimeWarp.Ramani.Packages

- `source/timewarp-ramani-packages/definition-validator.cs`: `definition` -> `packageModelDefinition`
- `source/timewarp-ramani-packages/package-conformance.cs`: `definition` -> `packageModelDefinition`
- `source/timewarp-ramani-packages/package-model-builder.cs`: `visibility` -> `packageImportVisibility`

##### TimeWarp.Ramani.Pele

- `source/timewarp-ramani-pele/ramani-state-diagram.cs`: `definition` -> `stateMachineDefinition`
- `source/timewarp-ramani-pele/ramani-state-diagram.cs`: `options` -> `ramaniDiagramOptions`

##### TimeWarp.Ramani.Taratibu

- `source/timewarp-ramani-taratibu/machine-journal.cs`: `machine` -> `restorableMachine`
- `source/timewarp-ramani-taratibu/machine-journal.cs`: `options` -> `machineJournalOptions`

##### TimeWarp.Ramani.UseCases

- `source/timewarp-ramani-usecases/definition-validator.cs`: `definition` -> `useCaseModelDefinition`
- `source/timewarp-ramani-usecases/use-case-diagram.cs`: `definition` -> `useCaseModelDefinition`
- `source/timewarp-ramani-usecases/use-case-trace.cs`: `definition` -> `useCaseModelDefinition`

##### TimeWarp.Ramani.UseCases.Pele

- `source/timewarp-ramani-usecases-pele/ramani-use-case-diagram.cs`: `definition` -> `useCaseModelDefinition`
- `source/timewarp-ramani-usecases-pele/ramani-use-case-diagram.cs`: `options` -> `useCaseDiagramOptions`

### Review

- Round 1 (general, effort 3): 0 bug, 2 suggestion, 1 nit. See `review/review-framework.md` and
  `review/round-1/merged.md`. Fix pass: M1 fixed (37 Design labels relabeled to the renamed
  members, plus the in-text references such as `State.RefuseOthersDelegate`,
  `MachineConfiguration.EmptyMachineConfiguration`, `MachineRefuseOthersActivityModel`); M2 fixed
  (every id-only parenthetical removed, including those in converted member text; this Results
  now says which task ids stay); M3 fixed (`History` table row realigned, `NodeId` and `Read`
  text rewritten, the two "Initializes a new instance of the X class" restatements dropped).
- Round 2 (general, effort 2, fix delta 5615e6d): M1, M2, M3 re-verified fixed. One new open nit,
  M4: `source/timewarp-ramani-generators/models/refusal-model.cs:10-11` has a line that begins
  `//.` (left by the M2 removal) and still names `ReasonFactory` (now
  `ReasonFactoryActivityModel`). See `review/round-2/merged.md`.
- Fix pass for round 2: M4 fixed. `refusal-model.cs` lines 10-12 are one sentence naming
  `ReasonFactoryActivityModel`. The same id removal had left six more comment lines starting
  with `// ,` or `// ).` (`machine-chain-locator.cs`, `machine-step.cs`,
  `state-machine-builder.resolve.cs`, `ramani-generator.exhaustive-diagnostics.cs` twice,
  `machine-refusal.cs`); each now starts with its own text.
- Round 3 (general, effort 1, fix delta 6d8e7ea): M4 and the six sibling lines re-verified fixed;
  no new findings.
- **Review disposition: clean.** 3 rounds, roster general (effort 3 / 2 / 1). Final counts:
  bug 0; suggestion 2 fixed; nit 2 fixed; 0 open, 0 wontfix. Artifacts:
  `review/review-framework.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
