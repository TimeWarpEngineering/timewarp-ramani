# Recommendations

- Session: claude-opus-5-6 / c12438ed-9591-48c1-bb3e-418692557933 (2026-12-26)
- Built from: `disposition.md`, with its corrected texts for the nine `Revise` rows
- Snapshot: `b4d8a17c8`
- These are proposals. No task was filed and no code was changed.

## Summary

There are 36 candidate tasks, T1 to T36. They cover all 102 findings.

- **Start with T1.** Code in a pull request can get a NuGet publish key today.
- **Then T2, T8, T4 and T5.** T2 is a check that never checks anything. T8 fixes class model errors that point to the wrong line. T4 and T5 let DevTools draw the ganda and amuru machines.
- **Seven tasks wait for an answer from you:** T30 to T36. The six questions are [at the end](#questions-for-the-owner).
- **Low priority tasks can be turned down without risk today.** They fix cases that no org repository has, or they only clean up.

### Limits of the evidence

| | Count | IDs |
|---|------:|-----|
| Not double-checked | 0 | |
| Correction not confirmed | 0 | |
| Not independently verified | 1 | RR-machine-read-02, in T15 |

- **Coverage is partial.** Nearly all product code was read, but the tests were only sampled (`coverage.md`).
- **Nothing was built or tested.** Each task should first reproduce its defect with a failing test.
- **"No user"** means none in the org's `master` checkouts on this machine.

## Candidate tasks

Priority:

- **High:** ordinary use in the org meets the problem today.
- **Medium:** a real defect with little effect today, or a change that removes the cause of several defects.
- **Low:** a case nobody has yet, or cleanup.

A task never depends on a later one. "Part" means that another task has the rest of that finding. T28 and T29 clean up in other repositories after an earlier task has fixed the finding here. Tasks outside this repository name theirs in bold.

| # | Task | Priority | Depends on | Findings |
|---|------|----------|------------|----------|
| T1 | Give only a release job the right to publish, and run CI for every packed file | High | - | RR-hosts-01 (part), RR-hosts-04 |
| T2 | Make `verify-samples` publish and run the AOT sample | High | - | RR-hosts-02 |
| T3 | Report the real reason when a release stops, and remove repeated checks and unused files | Medium | - | RR-hosts-03, RR-hosts-08, RR-hosts-09 (part) |
| T4 | **timewarp-dev-tools:** give diagram readers the solution's compilation | High | - | RR-static-readers-01 (part) |
| T5 | Read models with that compilation (widen open task 051) | High | T4 | RR-static-readers-01 (part), RR-static-readers-09 |
| T6 | Fix what the static readers lose, mislink or report wrongly | Medium | - | RR-static-readers-02, RR-static-readers-03, RR-static-readers-04, RR-static-readers-05, RR-static-readers-06, RR-static-readers-10, RR-x-03 |
| T7 | Test that the static readers keep up with the builders and the other writers | Medium | T6 | RR-static-readers-07, RR-static-readers-08 |
| T8 | Point class model errors to the right call, and reject members named like their class | High | - | RR-class-generator-01, RR-class-generator-02 |
| T9 | Make `Build()` and the class generator apply the same rules | Medium | T8 | RR-class-generator-04, RR-class-dsl-01, RR-class-dsl-02, RR-class-dsl-05, RR-class-dsl-09 |
| T10 | Replace strings with types in the class generator, and delete its unused sort | Low | T9 | RR-class-generator-05, RR-class-generator-06, RR-class-generator-07, RR-class-generator-10 (part), RR-class-generator-11 |
| T11 | Clean up the class DSL's public surface | Low | T10 | RR-class-dsl-03 (part), RR-class-dsl-04 (part), RR-class-dsl-06, RR-class-dsl-08, RR-class-dsl-10, RR-class-dsl-11, RR-class-dsl-12, RR-class-generator-09 |
| T12 | Ship the Sources package as files that compile without changes | Medium | - | RR-class-generator-03 |
| T13 | Report every error from `Build()`, in all five builders | Medium | - | RR-class-dsl-07, RR-uml-dsls-14 |
| T14 | Fix four run-time defects in restore, history, cancellation and shutdown | Medium | - | RR-machine-emit-02, RR-machine-emit-04, RR-machine-emit-06, RR-x-02 |
| T15 | Confirm, then fix, the rejected refusal factory | Low | - | RR-machine-read-02 |
| T16 | Fix wrong and missing errors from the machine generator | Medium | - | RR-machine-read-01, RR-machine-read-03, RR-machine-read-04, RR-machine-read-08, RR-machine-read-09, RR-machine-dsl-08, RR-machine-emit-03 |
| T17 | Compare the machine rules of `Build()` and the generator, and cache each machine alone | Medium | T16 | RR-machine-read-05, RR-machine-read-06, RR-machine-read-07 |
| T18 | Clean up the machine DSL and the code it generates | Low | - | RR-machine-emit-08, RR-machine-emit-09, RR-machine-dsl-07, RR-machine-dsl-09, RR-machine-dsl-10 (part) |
| T19 | Fix the cycle rules for use cases and packages, and say more in package violations | Medium | - | RR-uml-dsls-01, RR-uml-dsls-02, RR-uml-dsls-06 (part), RR-uml-dsls-11, RR-uml-dsls-12, RR-uml-dsls-16 (part) |
| T20 | Delete the Mermaid sequence writer and the rules that can never apply | Low | - | RR-uml-dsls-07, RR-uml-dsls-08, RR-uml-dsls-10, RR-uml-dsls-16 (part) |
| T21 | Replace six Blazor components with one base, and respect the caller's font | Low | - | RR-diagrams-02, RR-diagrams-09, RR-hosts-10 (part) |
| T22 | **timewarp-pele:** own the font default, text escaping, safe ids and the accessible name | Medium | - | RR-diagrams-06 (part), RR-diagrams-07 (part), RR-diagrams-08 (part) |
| T23 | Use those in the diagram adapters, and delete the copies | Medium | T22 | RR-diagrams-01, RR-diagrams-04, RR-diagrams-06 (part), RR-diagrams-07 (part), RR-diagrams-08 (part), RR-diagrams-11, RR-diagrams-12 |
| T24 | Correct the documentation, notices and demo comments | Low | - | RR-hosts-11 (part) |
| T25 | **timewarp-ganda:** check publish rights in the audit, and stop committing walk prompts | Medium | - | RR-hosts-01 (part), RR-hosts-09 (part) |
| T26 | **timewarp-nuru:** put the shared release steps in `TimeWarp.Nuru.DevCli` | Medium | - | RR-hosts-07 (part) |
| T27 | Use the shared release steps, and delete this repository's copy | Medium | T3, T26 | RR-hosts-07 (part) |
| T28 | **timewarp-architecture:** drop two workarounds after the next Ramani release | Low | T12, T19 | RR-class-generator-03, RR-uml-dsls-12 |
| T29 | **timewarp-muundo:** drop two workarounds after the next Ramani and Pele releases | Low | T19, T22 | RR-uml-dsls-11, RR-diagrams-07 (part) |
| T30 | **timewarp-ganda:** remove the unused journal adapter references | Medium | Question 1 | RR-hosts-06 (part) |
| T31 | Delete the journal adapter | Medium | Question 1, T30 | RR-hosts-05, RR-hosts-06 (part), RR-hosts-11 (part) |
| T32 | Define what a failed step leaves behind, and share the pump code | Medium | Question 5, T18 | RR-x-01, RR-machine-emit-01, RR-machine-emit-05, RR-machine-emit-07 |
| T33 | Let a machine report the transitions it fired, and delete the search for them | Medium | Questions 1 and 6 | RR-machine-dsl-01, RR-machine-dsl-02, RR-machine-dsl-03, RR-machine-dsl-04, RR-machine-dsl-05, RR-machine-dsl-06, RR-machine-dsl-10 (part) |
| T34 | Record who the generated class records are for | Low | Question 2, T11 | RR-class-generator-08, RR-class-generator-10 (part), RR-class-dsl-03 (part), RR-class-dsl-04 (part) |
| T35 | Record who the interaction DSL is for, and fix it if someone will use it | Low | Question 3, T20, T23 | RR-uml-dsls-15, RR-uml-dsls-03, RR-uml-dsls-04, RR-uml-dsls-05, RR-uml-dsls-06 (part), RR-uml-dsls-09, RR-diagrams-03 |
| T36 | Record who the Blazor package is for, and settle the overlay and run-time labels | Low | Question 4, T21, T23 | RR-diagrams-05, RR-diagrams-10, RR-hosts-10 (part) |

## Task details

The line numbers and full reasoning are in `disposition.md`, and in the boundary file that `findings.md` links for each ID.

### T1

- **Change:** split `.github/workflows/workflow.yml` into two jobs. Only the release job gets `id-token: write`, and it never builds pull request code. timewarp-pele already has this split.
- **Also:** replace the push `paths` list with `paths-ignore: ['kanban/**']`.
- **Limit:** a pushed branch can still edit the workflow file. Only a GitHub environment named in the NuGet policy stops that. Someone with access to NuGet.org has to set it, and nobody has checked the policy yet.
- **Done when:** a pull request run has no `id-token` permission, and a release still publishes.

### T2

- **Change:** the command publishes `samples/ramani-aot-host`, runs it and returns its exit code. `dev workflow` then calls it. If that is too slow for pull requests, run it on `master` only.
- **Keep:** the command name, because `ganda repo audit` requires it.
- **Done when:** a broken sample makes the command fail.

### T3

- **Change:** use `CheckVersionAbort.FormatAbortReason`, so a failed lookup no longer says "version already released".
- **Delete:**
  - the second `AssertNuGetOrgPush` call and the second scan for unexpected packages; keep the id guard in `AssertPublicNupkg`
  - `oracle-ci-fix-1-20261207t003000691z.prompt.md` and `tools/dev-cli/source/Directory.Build.props`
- **Also:** ignore `oracle-*.prompt.md`.

### T4

- **Change:** a diagram reader gets one file today. Let it also get the real compilation of the project, which DevTools already loads.
- **Why here:** `IDiagramModelReader` belongs to that repository. This is option (c) of open task 051.

### T5

- **Change:** use the compilation from T4 instead of one file with empty stand-ins. Share it, and what was read from it, between the readers.
- **Filing:** widen task 051 instead of making a second task. It has the same preferred fix, for class models whose profile is in another file.
- **Done when:** a fixture machine spread over two files draws, and so do the ganda and amuru machines.

### T6

- **Class diagrams:** keep the `{pre, post, guarded}` marker in `ToClassDb`.
- **`Elements`:** accept only calls to Ramani builder methods. Prefer a declaration over a reference when linking a state.
- **Object models:**
  - Report the class model's own first error instead of RMR007.
  - Report RMR005 for each statement in a mixed lambda that is not a call.
- **Texts:**
  - The readme should say three helper members, not four.
  - It should also say which rules between machines the reader does not run.
  - Correct the other comments in RR-static-readers-10, and add the three missing usings.

### T7

- **First test:** compare the state diagram statements of the three writers, with behavior text left out.
- **Second test:** use reflection to check that every public builder method has a case in the replay tables, except `Build`.

### T8

- **Location:** start it at the method name, as `CallLocation` does in the machine reader.
- **CM007:** report it in both validators for a member named like its class, and for the names every record has. Correct a text fixture only when the new rule makes it fail.
- **Done when:** a test checks the reported line, and a test covers each reserved name.

### T9

- **First step:** one table of bad models, run through both sides and compared by rule id.
- **Then fix what it shows:**
  - an operation without `Done()`
  - an inherited second composition
  - a `[StereotypeConstraint]` method that is not public and static, reported in the generator only
  - name clashes with inherited members, through one member list on `ClassHierarchy`

### T10

- **Multiplicity:** parse it once and keep the bounds, with the original text for messages. Do not make `IsSingle` follow `IsOptional`, because `1` is single but not optional.
- **Types:** keep the descriptor in `DiagnosticInfo`, and use enums for the two kinds.
- **Smaller changes:** delete `Order` and `Visit`, add `global::` to the three run-time names, and correct the caching claim in the readme.

### T11

- **Overloads:** delete the six old association overloads and the seven-argument rule. After that, look up arguments by name first, then by position.
- **OM009:** make it a `Warning`, and delete its special case.
- **Unused members:** delete `InstanceName` and `IsConstrained`, and make the validators internal. The test project then needs `InternalsVisibleTo`. Keep the three `Multiplicity` members and `Metaclass.Operation`.
- **Smaller changes:**
  - Use one internal helper for the repeated `Apply` code.
  - Use `ModelTypes.Bare` for the `global::System.` prefix.
  - State the back-reference limit in the validator Design and the glossary.
  - Correct the Design texts.

### T12

- **Change:** when the package is packed, name the files `.g.cs` and add the header. Do not add the header to the source files, because it would turn off this repository's analyzers.
- **Done when:** `dev pack` fails for a shipped file without the header.

### T13

- **Change:** put every error message in the exception, one per line.
- **Also:** link one internal file with the ASCII identifier check into the interaction, use case and package projects. `csharp-names.cs` is not a replacement, because it rejects C# keywords.
- **Done when:** a model with two errors reports both, in each builder.

### T14

- **Restore:** complete the pump when a machine is restored into its final state.
- **Deep history:** always emit the `IsComposite` guard. This is right under either answer to question 5.
- **Host token:** dispose its registration in `Complete` and `Fail`.
- **Failed pump:** cancel the running activities, because nothing else can stop them.

### T15

- **First step:** write a failing generator test for `.Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")`. If the test passes without a change, the finding is wrong and the task ends there.
- **Why:** the challenge could not settle this finding. A later compiler check supports it, but the generator itself was never run.
- **Change:** when several overloads fit, a lambda selects the one that takes a delegate.
- **Reach:** no product uses this overload today.

### T16

- **False errors:** skip the point and context checks when the submachine already has an error.
- **Behavior check:** fix the four cases in RR-machine-read-03. Exempt only the member path being matched, so a real capture inside a subpattern is still found.
- **Violation rows:**
  - Set `IsViolation` for `.On<InvariantViolated>()`.
  - Refuse an exit point on violation and fault rows, in `Build()` too.
  - Warn about a violation row that can never fire.
- **Submachine history:** report SM025, because a restore loses it.
- **Comments:** correct them, and delete the id lists that go out of date.

### T17

- **First step:** one table of ill-formed machines, run through both sides. The enum alias in RR-machine-read-05 is a known difference.
- **Caching:** use `SelectMany`, and add a caching test. The cost was not measured.
- **Shared files:** link the three model files from the Sources project, and keep one copy of each interpreter helper. `timewarp-ramani-roslyn` compiles both folders today, so it must include the shared files only once.

### T18

- **Generated code:** emit the waiter only for machines with a do-activity.
- **Mailbox:** delete `MaxConcurrentStepCount`, and make `QueuedCount` internal. The test project then needs `InternalsVisibleTo`.
- **Builders:** use one internal closed type for a transition's target.
- **Smaller changes:** delete `ElseName` and `IsRefuseOthers`, and correct the comments. Leave the `trace-coverage.explain.cs` comment for T33.

### T19

- **UC002:** turn the extend edge round, and change the test that pins it. Keep the visiting set in `use-case-trace.cs`, let it throw, and correct its comment.
- **PK005:** build the graph from `AllowedTargets`, and keep each edge's `allowCycle` mark.
- **Use case names:** refuse unknown names and repeated relationships.
- **Packages:** add the observed edge to `PackageViolation`, and `because:` to `Depends`. Do not add the other two words from RR-uml-dsls-12.

### T20

- **First step:** move the activation tests to the Pele writer. Then delete `SequenceDiagram`.
- **Also delete:** IN005, and the unused severities in Interactions and Packages. Use cases keep theirs.
- **Smaller changes:** add collaborators to the default catalog of `Validate`, and correct the `break` comment.

### T21

- **Change:** one generic base component. Then set `--pele-font` in that one place from the caller's font.
- **Demo:** add the object and package diagrams to the stage CSS.
- **Order:** this does not have to wait for question 4, unless you plan to delete the package.

### T22

- **Change:**
  - Default to Arial when no measurer is given.
  - Add two public methods, one for label text and one for safe state ids.
  - Write the accessible name as an `aria-label`, which needs no id.

### T23

- **Change:** delete the font, text and id copies here, and set the accessible name to the model name. The machine generator keeps its own copy, because it cannot reference Pele.
- **Fixes:** escape guards, notes and titles. Include the containing type in signal labels.
- **Cleanup:** delete the guards that can never be false, and correct the comments that cite another repository's tasks.

### T24

- **Change:** correct the four rows of RR-hosts-11 that are not under `source/timewarp-ramani-taratibu/`.
- **Done when:** a test compiles the example in `documentation/refusals-and-exhaustiveness.md`.
- **Separate:** open task 050 covers the version bump text in the releasing guide.

### T25

- **Audit:** report a job that can run on `pull_request` and has `id-token: write`.
- **Walks:** write the CI fix prompt outside the repository, or never stage it. Seven other org repositories also have such files in their root.

### T26

- **Change:** move the shared steps of the three release files next to the promotion code.
- **Decide there:** whether the release job must check the audit attestation. This repository's copy does not, and no source says whether that is intended.

### T27

- **Change:** call the shared steps, and keep only this repository's package rules.

### T28

- **Change:** delete the build target that rewrites the Sources files, and use `because:` instead of the model's own reasons. Its refusal table and its loop stay.

### T29

- **Change:** call the package check once and read the edge from each violation. Delete the copy of the font pin.

### T30

- **If the answer is no:** remove `TimeWarp.Ramani.Taratibu` from the four project and props files and from `Directory.Packages.props`, with its global usings.
- **If yes:** drop this task.

### T31

- **If no:** delete the project, its tests and its package entry.
- **If yes:** keep it. Refuse a machine with a do-activity in the constructor, correct the three comments in RR-hosts-11, and record the user in the Design.

### T32

- **If yes:** put the starting configuration back when a step fails.
  - Restart a do-activity that the exit stopped.
  - Keep queued signals that did not come from the failed step.
- **If no:**
  - Keep the region slot until entry overwrites it, and change `IsEntryStillPending` and `CollectLeaves` with it.
  - Refuse further signals after a failure that leaves a composite without a substate.
  - Write in the Design what happens to the queue.
- **Last step, either way:** share the pump code that does not depend on the machine's shape.
- **Done when:** for flat, composite and orthogonal machines, a test fails a step, sends an ignored signal, and restores from the reported configuration.

### T33

- **If yes:** add the fired rows to `MachineStep`, only while an observer is attached. Then delete the search. Entry point transitions still need a counting rule.
- **If no:** fix the five defects one by one.
- **Why question 1 matters:** if the journal adapter stays, it must store the fired rows too.

### T34

- **Either way:** write the intended use in the Design of `class-model-generator.cs`.
- **Only with a user:**
  - Report CM010 for a name that the generated file cannot see.
  - Refuse an invariant that reads a back-reference.
  - Let a record name its model.

### T35

- **Either way:** write the intended use in a Design region.
- **Only with a user:**
  - Store the interaction as a tree. Then fix `neg` and `critical`, the exclusive fragments, the operator enum and the unknown names.
  - Draw a lifeline as `name : Class`.

### T36

- **Either way:** write the intended user in a Design region.
- **Overlay:** delete it, unless Muundo's page will use it.
- **Run-time labels:** if a product draws machines at run time, let the generator emit the label table. If not, remove that path.
- **Demo:** if the package stays, move the repeated page code into `DiagramStage`.

## Questions for the owner

| # | Question | Recommended answer | Recommendations that depend on it |
|---|----------|--------------------|-----------------------------------|
| 1 | Is any product going to use the journal adapter, `TimeWarp.Ramani.Taratibu`? | No. Delete it. ganda references it but uses none of its types. | T30, T31, and one part of T33 |
| 2 | Is a product going to use the generated class records and object models? | Keep them and write down the intended use. Until there is a user, make only the small fixes. | T34 |
| 3 | Is a product going to use the interaction DSL, `TimeWarp.Ramani.Interactions`? | Keep it and write down the intended use. Until there is a user, only delete code. | T35 |
| 4 | Who is `TimeWarp.Ramani.Blazor` for, and should the overlay of observed package edges stay? | Write down the intended user. Delete the overlay, unless Muundo's page will use it. | T36 |
| 5 | When a step fails, should the machine go back to the configuration it had before the step? | Yes. A flat machine already does. Exit behaviors that have already run are not undone. | T32 |
| 6 | Should a machine report which transitions it fired, so that `TraceCoverage` no longer has to work them out? | Yes, but only while an observer is attached. Five defects come from working them out. | T33 |

Status: complete
