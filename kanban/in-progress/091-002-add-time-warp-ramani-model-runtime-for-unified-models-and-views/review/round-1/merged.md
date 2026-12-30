# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dead4d7eed29b1d6ccdd9821378d1bda4c452509..d464bcaa495f204bad09f0f7764eb0151f9ae7de
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-interactions/interaction-builder.cs:343

Violation. The new public methods AsPackage, AsClass and AsActor on InteractionBuilder have no replay case in source/timewarp-ramani-roslyn/replay/interaction-replay.cs (DispatchInteraction, line 73), so an existing repo test fails. Trigger (produced): run ReplayCoverage_Given_.PublicBuilderMethods_Should_HaveReplayCases. Checked with one targeted command, to confirm this suspected bug: tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-method PublicBuilderMethods_Should_HaveReplayCases. Result: failed 1 of 1, 'Missing replay cases for InteractionBuilder in interaction-replay.cs: [AsPackage, AsClass, AsActor]'. Impact: CI is red, and the static reader cannot read an Interaction chain that uses a pin. Fix: add the three arms to DispatchInteraction ("AsPackage" => interactionBuilder.AsPackage(), and the same for AsClass and AsActor). Do not exclude the names in the test. Recurrence: the ReplayCoverage test already prevents this once it is run.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/091-002-add-time-warp-ramani-model-runtime-for-unified-models-and-views/work.md:59

Violation. The recorded validation does not cover the change. The diff adds public API to TimeWarp.Ramani.Classes, Interactions, Packages and UseCases, but '### How to validate' records only a build, the new model test project (8/8) and the audit. No existing test project was run. Trigger (produced): the record as written, which missed the failure in M1. Impact: the Results read as green while a repo test fails. Fix: after fixing M1, run ./bin/dev test and record its result in work.md, including the Roslyn, classes, interactions, packages and use-case test projects. Recurrence: CI runs the full suite, and the recorded result should match it.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-model/model-use-case-builder.cs:36

Opportunity. RealizedBy and RealizedByPackage register the realization on the ModelBuilder immediately, but the use case joins the model only in Done(). Trigger: .Package("Reporting", p => p.UseCase("PostJournalEntry").RealizedBy("RecordAndPostEvent")) with the trailing Done() forgotten. It compiles, because the configure lambda is an Action and discards the returned builder. Impact: Build() succeeds, the use case is silently missing from Elements, and ModelDefinition.Links contains a link whose Source is not an element, so the readers in 091-003 and 091-004 would get a dangling cross-reference. Fix: keep the realizations in ModelUseCaseBuilder and hand them to the ModelBuilder in Done(). Preferably also make Build() reject a use case that was started and never completed. Recurrence: a model test that omits Done() and asserts the outcome.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-model/model-builder.relationships.cs:9

Opportunity. Stereotypes can be authored on a Model but can never be valid. Association, Aggregation, Composition and Generalization take Action<StereotypeBuilder>, and the package-level Class and Enumeration builders expose Apply(...), but ModelBuilder does not forward ClassModelBuilder.ApplyProfile<TProfile>(). Trigger: any .Apply(new SomeProfile.X()) inside a Model. ProfileRules reports CM016 as an error, and its message says to call ApplyProfile<X>(), which does not exist on ModelBuilder. Impact: part of the public API always throws, and the org's profiled class models (for example timewarp-financial source/container-apps/web/platform/postgres/ledger-model.cs:22) cannot be expressed in a unified model. The contract neither lists nor defers profiles. Fix: add ModelBuilder.ApplyProfile<TProfile>() with the same DynamicallyAccessedMembers annotation, forwarding to ClassModelBuilder, plus a test that applies one stereotype. If profiles are meant to be out of scope, list them under Deferred in documentation/unified-model.md instead. Recurrence: a coverage test that compares ClassModelBuilder's public methods with the model builders, like ReplayCoverage.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/public-package-publish.cs:38

Opportunity. TimeWarp.Ramani.Model is listed before TimeWarp.Ramani.Interactions, which it depends on. PublicPackages returns packages in NuGetOrgPackageIds order and the release pushes them one at a time in that order (workflow-command.release-publish.cs:132). Every other entry follows its dependencies. Trigger: a push that fails between the two entries. Impact: nuget.org holds a TimeWarp.Ramani.Model version that cannot restore until the release is resumed. Fix: move the TimeWarp.Ramani.Model line to just after TimeWarp.Ramani.Interactions. Recurrence: a check in AssertPublicNupkg or PublicPackages that each package's Ramani dependencies appear earlier in the list.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-interactions/interaction-builder.cs:4

Opportunity. Design regions do not cover the new members and choices. The interaction-builder Design region documents its public members one by one, but says nothing about AsPackage, AsClass and AsActor (they pin the last unqualified lifeline and only a unified model reads the pin) or about Build(ClassModelDefinition), which binds the root and every Also collaborator and replaces their own BoundTo. The three new Project methods are also missing from the Design regions of ClassModelDefinition, PackageModelDefinition and UseCaseModelDefinition, including that Project does not re-run the validator. The choice of namespace TimeWarp.Ramani.Models for assembly TimeWarp.Ramani.Model, made so that Model.Named is unambiguous, is recorded only in work.md, not in source or in documentation/unified-model.md, although consumers and task 091-003 need it. Trigger: the next reader of these files. Impact: the intent is lost or guessed. Fix: add those entries, add a Design region to source/timewarp-ramani-model/model.cs for the namespace, and state the namespace in the Package layout section of the contract.

## Reviewer summary

Round 1 review of task 091-002 at d464bca. The unified model runtime follows the contract in documentation/unified-model.md: package ownership, structural edges through AllowsReference, navigation-only lifelines, view filtering, staged machine checks and UM001 to UM012 all match when read against the code. The implementer's restatement matches the task, so there is no misread to record.

The change can't ship yet because it breaks an existing test. AsPackage, AsClass and AsActor were added to InteractionBuilder without replay cases in the Roslyn reader, so ReplayCoverage fails and CI will be red (M1). The recorded validation ran only the new model test project, which is why this was missed (M2). Three suggestions and one nit are also open:
- M3: a use case with no Done() leaves a dangling link.
- M4: stereotypes can be authored on a Model but can never be valid.
- M5: the new package publishes before one of its dependencies.
- M6: Design regions do not cover the new members or the namespace choice.

I ran one targeted command, to check M1: tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-method PublicBuilderMethods_Should_HaveReplayCases. It used the binary the implementer had already built and failed 1 of 1. I ran no build, full test run or audit. I did not write to work.md, because the review has no disposition yet.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
