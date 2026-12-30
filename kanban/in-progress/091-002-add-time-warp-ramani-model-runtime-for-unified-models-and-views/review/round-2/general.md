# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d464bcaa495f204bad09f0f7764eb0151f9ae7de..eb51eef444175a0eea5f7eec23e0d78b4cc14210
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/interaction-replay.cs:75

Violation. AsPackage, AsClass and AsActor on InteractionBuilder had no replay case, so ReplayCoverage failed. Fixed: DispatchInteraction now has an arm for each of the three, and they also apply inside Also because it replays the same builder type. The coverage test is unchanged, so the check was not weakened. The record shows the Roslyn tests at 26/26.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/091-002-add-time-warp-ramani-model-runtime-for-unified-models-and-views/work.md:47

Violation. The recorded validation did not cover the existing projects whose public API changed. Fixed: work.md now records passing runs for the model, Roslyn, classes, interactions, packages and use-case test projects, plus the build and audit. These are the projects the finding named. CI runs the full suite, including the Pele, DevTools and core projects that the record does not list.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-model/model-use-case-builder.cs:37

Opportunity. A use case without Done() left a dangling realization link. Fixed: ModelUseCaseBuilder keeps its realizations and passes them to ModelBuilder.CompleteUseCase in Done(), and Build() throws "Use case 'X' requires Done()." while any use case is pending. UnfinishedUseCase_Should_RequireDoneBeforePublishingLinks covers it.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-model/model-builder.cs:50

Opportunity. Stereotypes could be authored on a Model but never be valid. Fixed: ModelBuilder.ApplyProfile<TProfile>() forwards to ClassModelBuilder with the same DynamicallyAccessedMembers annotation and Profile constraint. AppliedProfile_Should_AllowClassStereotype covers it.

### M5 — Severity: nit — Status: fixed

- Location: tools/dev-cli/endpoints/public-package-publish.cs:40

Opportunity. TimeWarp.Ramani.Model was published before TimeWarp.Ramani.Interactions, which it depends on. Fixed: it is now listed directly after Interactions, so all of its dependencies come first.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-interactions/interaction-builder.cs:25

Opportunity. Design regions did not cover the new members or the namespace choice. Fixed: entries were added for the three pins, Build(ClassModelDefinition) and the three Project methods, and they match the code. model.cs has a Design region for the namespace, and the contract's Package layout section states it.

### M7 — Severity: nit — Status: wontfix

- Location: documentation/unified-model.md:33

Opportunity, documentation drift. The fix pass added ModelBuilder.ApplyProfile<TProfile>() and a Build() error for a use case without Done(), but documentation/unified-model.md mentions neither. Trigger (produced): task 091-003 names this document as its contract, and its reader has to replay the Model chain. Impact: the reader could miss ApplyProfile or accept an unfinished use case. Fix: add one sentence on ApplyProfile under Model and views, and a row for the unfinished use case in the diagnostics table. Recurrence: extend the ReplayCoverage test to ModelBuilder in 091-003. Wontfix here: the runtime behavior is correct and tested, and the document can be corrected in 091-003 when the reader is written, so it does not hold this walk.

## Reviewer notes

Reviewed the fix delta fe14cf5..eb51eef against M1 to M6, the task, the restatement and documentation/unified-model.md. I read all of the delta and the TimeWarp.Ramani.Model source except model.cs, which I read only as a diff. I also read the three Project methods, the interaction replay and its coverage test, the use-case builder and the publish list.

All six findings are resolved in the code, and no test was loosened. The unfinished use case check runs after the collected UM errors and before the lowered definitions are built, so it cannot hide an earlier error. A duplicate use case name still fails when it is declared. The new Design text for Project matches what each method does.

The recorded results now cover the projects M2 named. File times show the Roslyn and model test outputs were rebuilt after the fixes. I ran no gates and no targeted test.

One documentation nit (M7) is recorded as wontfix. Nothing is open.
