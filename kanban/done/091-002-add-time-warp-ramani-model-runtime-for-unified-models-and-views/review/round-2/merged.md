# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d464bcaa495f204bad09f0f7764eb0151f9ae7de..eb51eef444175a0eea5f7eec23e0d78b4cc14210
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/interaction-replay.cs:75

Violation. AsPackage, AsClass and AsActor on InteractionBuilder had no replay case, so ReplayCoverage failed. Fixed: DispatchInteraction now has an arm for each of the three, and they also apply inside Also because it replays the same builder type. The coverage test is unchanged, so the check was not weakened. The record shows the Roslyn tests at 26/26.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/091-002-add-time-warp-ramani-model-runtime-for-unified-models-and-views/work.md:47

Violation. The recorded validation did not cover the existing projects whose public API changed. Fixed: work.md now records passing runs for the model, Roslyn, classes, interactions, packages and use-case test projects, plus the build and audit. These are the projects the finding named. CI runs the full suite, including the Pele, DevTools and core projects that the record does not list.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-model/model-use-case-builder.cs:37

Opportunity. A use case without Done() left a dangling realization link. Fixed: ModelUseCaseBuilder keeps its realizations and passes them to ModelBuilder.CompleteUseCase in Done(), and Build() throws "Use case 'X' requires Done()." while any use case is pending. UnfinishedUseCase_Should_RequireDoneBeforePublishingLinks covers it.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-model/model-builder.cs:50

Opportunity. Stereotypes could be authored on a Model but never be valid. Fixed: ModelBuilder.ApplyProfile<TProfile>() forwards to ClassModelBuilder with the same DynamicallyAccessedMembers annotation and Profile constraint. AppliedProfile_Should_AllowClassStereotype covers it.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/public-package-publish.cs:40

Opportunity. TimeWarp.Ramani.Model was published before TimeWarp.Ramani.Interactions, which it depends on. Fixed: it is now listed directly after Interactions, so all of its dependencies come first.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-interactions/interaction-builder.cs:25

Opportunity. Design regions did not cover the new members or the namespace choice. Fixed: entries were added for the three pins, Build(ClassModelDefinition) and the three Project methods, and they match the code. model.cs has a Design region for the namespace, and the contract's Package layout section states it.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/unified-model.md:33

Opportunity, documentation drift. The fix pass added ModelBuilder.ApplyProfile<TProfile>() and a Build() error for a use case without Done(), but documentation/unified-model.md mentions neither. Trigger (produced): task 091-003 names this document as its contract, and its reader has to replay the Model chain. Impact: the reader could miss ApplyProfile or accept an unfinished use case. Fix: add one sentence on ApplyProfile under Model and views, and a row for the unfinished use case in the diagnostics table. Recurrence: extend the ReplayCoverage test to ModelBuilder in 091-003. Wontfix here: the runtime behavior is correct and tested, and the document can be corrected in 091-003 when the reader is written, so it does not hold this walk.

## Reviewer summary

Round 2 review of task 091-002 at eb51eef, covering the fix delta since fe14cf5. All six round 1 findings are fixed, and I found no new bugs. The implementer's restatement matches the task, so there is no misread to record.

- M1: the Roslyn interaction reader now replays AsPackage, AsClass and AsActor. The coverage test was not changed to make it pass.
- M2: the recorded results now cover six test projects, all passing: model 10/10, Roslyn 26/26, classes 234/234, interactions 34/34, packages 53/53, use cases 48/48.
- M3: a use case hands over its realization links only in Done(), and Build() rejects one that was never finished.
- M4: ModelBuilder.ApplyProfile exists and has a test.
- M5: TimeWarp.Ramani.Model now publishes after TimeWarp.Ramani.Interactions.
- M6: the Design regions and the contract's namespace note were added.

One new nit, M7, is recorded as wontfix: documentation/unified-model.md does not mention ApplyProfile or the unfinished use case error. The code is right, but task 091-003 builds its reader from that contract, so both facts should be added there.

I ran no build, tests or audit; the test numbers come from the implementer's record. The Pele, DevTools and core Ramani test projects are not in that record, so CI is the check for those. I added the review disposition (accepted-exceptions) to Results in work.md and left it unstaged for the host.
