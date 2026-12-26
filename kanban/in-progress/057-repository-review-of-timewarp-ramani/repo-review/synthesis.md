# Synthesis

- Session: claude-opus-5-6 / 01d27266-94c6-4d7f-a3b0-5e54c528b673 (2026-12-23)
- Snapshot: b4d8a17c8. The source checkout was at 2679c5b, which differs from it only by this review's own `task.md`.
- Input: `findings.md` and all nine boundary files.
- Method: duplicates were merged, open questions between boundaries were followed into the code, and every open finding was ranked. No build, test or audit was run, and nothing was reproduced by running code.
- Independence: one model wrote all nine boundary files and this one. Agreement between them is not independent confirmation. The challenge should use a different model.

Path prefixes used below:

- `E/` = `source/timewarp-ramani-generators/emitters/`
- `R/` = `source/timewarp-ramani/`
- `J/` = `source/timewarp-ramani-taratibu/`

## Result

| | Count |
|---|---|
| Findings from the boundary reviews | 100 |
| Merged as a duplicate | 1 |
| Raised here, across boundaries | 3 |
| Open for the challenge | 102 |
| of these: Violations with a produced trigger | 22 |
| of these: Violations with a constructed trigger | 25 |
| of these: Opportunities | 55 |

What matters most:

1. **Publishing rights.** Code in a pull request runs with the permission that can get a NuGet publish key (RR-hosts-01).
2. **Defects an org repository can meet today.** DevTools cannot draw either product machine (RR-static-readers-01). Class model errors point to the wrong line (RR-class-generator-02).
3. **The most common cause is a rule written twice.** Two pieces of code hold the same rule, and nothing compares them. `TraceCoverage` is the largest case, with five defects from one cause.
4. **Many findings are about code that no product uses.** Four findings ask the owner who the intended user is. The answers decide how much of the other work is worth doing.

## Merged

| Merged | Into | Why |
|--------|------|-----|
| RR-uml-dsls-13 | RR-class-dsl-07 | The same defect in all five builders: `Build()` collects every error and puts only the first in the exception. One helper pattern fixes them together |

The surviving finding now covers these locations too: `source/timewarp-ramani-interactions/interaction-builder.cs:169`, `source/timewarp-ramani-usecases/use-case-model-builder.cs:152` and `source/timewarp-ramani-packages/package-model-builder.cs:103`.

These pairs look alike but stay separate, because each needs its own change:

| Pair | Difference |
|------|------------|
| RR-machine-read-05, RR-class-generator-04 | the same problem in two generators, with different rules and files |
| RR-machine-read-06, RR-class-generator-11 | the same caching problem in two generators; the second also corrects a readme |
| RR-machine-read-03, RR-class-generator-10 | copied author code that may not compile, in two readers |
| RR-static-readers-07, RR-diagrams-08 | the first is the mapping of a state diagram, the second is the rules for text and ids |
| RR-hosts-10, RR-diagrams-09 | the demo repeats itself, and so do the components it shows |
| RR-machine-dsl-01 to -05, RR-machine-dsl-06 | five defects, and the change that would remove their cause |

## Findings across boundaries

### RR-x-01

**Violation.** After a failed step, a machine can report a configuration that its own `Restore` refuses, and the journal stores it.

- **Location:** `E/machine-emitter.enter-exit.cs:155-158` (exit moves `State` to the parent); `E/machine-emitter.pump.cs:294` (`AbortStep` does not touch `State`); `E/machine-emitter.hierarchy.cs:79-82` (Restore refuses a composite without an active substate); `J/machine-journal.cs:199-233` (the row is written unchecked) and `RestoreAsync` in the same file (it reads the last row).
- **Trigger (produced):** in a machine with a composite state:
  1. A transition between two substates runs its exit. `State` is now the composite.
  2. The effect throws, and the caller handles the exception.
  3. Any later signal that does not leave the composite is reported as a step, even when it is ignored. Its configuration ends in the composite.
- **Impact:** `RestoreAsync` throws `MachineConfigurationNotValidException` for that row. `StartOrRestoreAsync` throws too, so the machine cannot be resumed from its journal. The failure appears at the next restart, long after its cause.
- **Intent:**
  - A step is reported "when the machine is stable again" (`R/machine-step.cs:5-6`).
  - Restore refuses "a composite as the innermost state" (`R/i-restorable-machine.cs:13-15`).
  - Leaving `State` at "the innermost state not yet left" is a stated decision (`E/machine-emitter.hierarchy.cs:22-23`). No Design region says what that means for the next step or for a journal.
- **Relation to other findings:**
  - RR-machine-emit-01 is the form with orthogonal regions, where the whole region is empty.
  - RR-machine-emit-04 mentions this case as "related", but its fix covers only the history slot. Without this ID, the case would have no owner.
- **Fix (needs a decision):** put the starting configuration back when a step fails. That gives the following:
  - A flat machine already behaves this way, and a test pins it (`tests/timewarp-ramani-tests/machine/step-log-machine.api.cs:73-88`).
  - A failed step has no journal row, so memory and journal then agree.
  - It would also fix RR-machine-emit-01 and the overwritten history in RR-machine-emit-04.
  - Open point: the exit has already stopped the state's do-activity. The decision must say whether it starts again.
- **Smaller fix:** refuse further signals after such a failure, with an error that says why.
- **Recurrence:** one test for each machine shape (flat, composite, orthogonal): fail a step, send an ignored signal, then restore from the reported configuration.
- **Reach:** no org product stores reported configurations today. ganda restores from its own stores, through `Restore(state, context)`.

### RR-x-02

**Opportunity (evidence gap).** Nothing stops a running do-activity when the machine's pump fails.

- **Location:** `R/machine-mailbox.cs:441-466` (`Fail`); `E/machine-emitter.activity.cs:163-183` (`ProcessPumpItem` aborts the step and rethrows).
- **Trigger (produced):** a step that nobody awaits throws. The pump stops for good, and `Completion` faults.
- **Impact:** an activity of the active state keeps running. Its end is dropped, and every later `Send` throws. So the machine can no longer leave the state, which is the normal way to cancel the activity. Only a host that set `HostCancellation` can stop it.
- **Gap:** the mailbox Design explains why the pump stops (`R/machine-mailbox.cs:33-41`). It does not say who stops the activity. RR-machine-emit-06 notes this gap, but its fix does not close it.
- **Checked for the one product user:** amuru's JSON-RPC session is not exposed today.
  - The signals it sends without waiting are `Started`, `Response` and `ChildExited`. Their guards and effects do not throw in the code read.
  - All three states with an activity have an `.OnFault()` row.
  - If a later change made one of them throw, `JsonRpcClient.DisposeAsync` would fail at its first `SendAsync`, before the fallback that stops the child process.
- **Fix:** cancel the active activities when the pump fails, or state in the Design that the host must do it. The generated machine already links each activity to a token.
- **Recurrence:** a test with a long activity and a failing step that nobody awaits. It expects the activity's token to be cancelled.

### RR-x-03

**Opportunity (documentation drift).** The static reader says it reports the build's diagnostics, but it skips the rules that compare machines.

- **Location:** `source/timewarp-ramani-roslyn/readings/state-machine-reading.cs:5-7`; `source/timewarp-ramani-roslyn/readme.md:45`; `source/timewarp-ramani-roslyn/ramani-model-reader.cs:89-119`.
- **Cause:** the reader runs the locator and `MachineValidator`. The rules across machines run in `RamaniGenerator.ResolveSubmachines` (`source/timewarp-ramani-generators/ramani-generator.cs:113`), which the reader does not compile.
- **Trigger (produced by ordinary code in this shape):** a machine that uses a submachine wrongly, for example with an entry point the submachine does not have.
- **Impact:** the build refuses the machine, and the reader draws it with no error. The rules are SM017, SM018, SM021 and SM025, the submachine case of SM026, and the context check of SM023.
- **What is already stated:** the readme's limits say that submachine references are not resolved across machines (`:72`). They do not say that errors are missed, and line 45 says the opposite.
- **Fix:** correct the Design region and line 45. Sharing `ResolveSubmachines` with the reader is the larger option, and it is not worth doing while no product uses submachines.
- **Recurrence:** none proposed for prose.
- **Origin:** `machine-read` passed this question on, and `static-readers` did not answer it.

## Root causes

### 1. One rule, two copies, no comparison

This is the most common cause in the review.

| The rule | The copies | Findings |
|----------|------------|----------|
| which transition fires | emitted code, `TraceCoverage` | RR-machine-dsl-01 to -06 |
| which machine is valid | `Build()`, the generator | RR-machine-read-04, -05; RR-machine-dsl-08 |
| which class model is valid | `Build()`, the generator | RR-class-generator-04, -05; RR-class-dsl-01, -09 |
| how a state diagram is drawn | generator, Pele adapter, static reader | RR-static-readers-07 |
| how a sequence is drawn | Mermaid writer, Pele writer | RR-uml-dsls-08 |
| how Pele reads text and ids | three adapters and Pele | RR-diagrams-01, -07, -08 |
| which calls a builder has | builders, replay tables | RR-static-readers-03, -08 |
| how a release runs | several repositories | RR-hosts-03, -07 |

The best remedy differs from row to row:

- **Delete a copy** where one has no user or can be replaced by data: RR-uml-dsls-08 and RR-machine-dsl-06.
- **Move the rule to its owner** where the owner is another package: RR-diagrams-07, RR-diagrams-08 and RR-hosts-07.
- **Compare the copies in a test** where both must stay: RR-machine-read-05, RR-class-generator-04, RR-static-readers-07 and RR-static-readers-08.

### 2. The state after a failure or a restart is not defined everywhere

RR-machine-emit-01 to -05, RR-hosts-05, RR-x-01 and RR-x-02. The Design covers a throwing exit. It does not cover a throwing effect in a composite, a released signal that fails, or a pump that stops. One decision about failed steps should come before the separate fixes.

### 3. Correct code gets the wrong error, or a wrong place

RR-class-generator-02, RR-machine-read-01, RR-machine-read-02, RR-static-readers-01, RR-static-readers-04, RR-hosts-03 and RR-class-dsl-07. These cost authors time today, and most fixes are small.

### 4. Packages without a known user

| Package or part | Finding |
|-----------------|---------|
| the journal adapter | RR-hosts-06 |
| generated class records, object models, contracts | RR-class-generator-08 |
| the interaction DSL | RR-uml-dsls-15 |
| the Blazor package and the overlay of observed edges | RR-diagrams-10 |

These are four separate questions for the owner, one per package. The review can state the evidence, but it cannot answer them. They should be routed together in the disposition phase.

### 5. Builders accept input that cannot be right

Most of the constructed Violations belong here, such as RR-uml-dsls-01 to -06 and RR-class-dsl-02 to -05. No org model has these cases today.

## Questions between boundaries, settled

| Question | Answer |
|----------|--------|
| Can an amuru session step fail with nobody waiting? (`machine-emit`) | Not in the code read. See RR-x-02 |
| What does the journal do when the last configuration is refused? (`machine-emit`) | It throws at restore. Nothing checks the row when it is written. See RR-x-01 |
| Does RR-machine-emit-05 reach ganda through a restored deferred queue? | No. ganda restores with `Restore(state, context)`, which brings no deferred signals. Only the other route is left, a failure earlier in the same process |
| Does the class generator have the caching problem of RR-machine-read-06? | Yes, confirmed in RR-class-generator-11 |
| How many copies of the font pin are there? | Seven: five adapters, the static reader, and one in timewarp-muundo. RR-static-readers' count of six leaves out timewarp-muundo |
| May `UseCases` and `Packages` depend on `Classes`? (evidence gap in `architecture.md`) | The notes of tasks 019 and 038 say both depend only on `TimeWarp.Builder`. The code follows this. No Design region or check holds the rule |

The last row does not become a finding, because the rule holds today. The proposed check stays with C1 to C4 in `architecture.md`: one test that feeds this repository's project references to `PackageConformance.Check`.

## Findings that affect each other

- **RR-class-dsl-08 before RR-class-generator-09.** Deleting the older overloads removes the second case of RR-class-generator-09.
- **RR-class-generator-05 before RR-class-dsl-11.** The first would use three `Multiplicity` members that the second would delete.
- **RR-class-dsl-06 fixes one row of RR-class-dsl-12.**
- **RR-class-generator-01** also covers the names every record has: `Clone`, `EqualityContract`, `ToString`, `Equals` and `GetHashCode` (found in `class-dsl`).
- **RR-hosts-06 before RR-machine-dsl-06.** One stated reason to keep the search in `TraceCoverage` is that it also works on a journal. That reason is weaker if the journal adapter goes.
- **RR-hosts-06 before RR-hosts-05**, three rows of RR-hosts-11, and the journal half of RR-x-01.
- **RR-uml-dsls-08 before RR-uml-dsls-04 and RR-diagrams-03.** Each of those is then fixed in one writer instead of two.
- **RR-uml-dsls-15 before RR-uml-dsls-03, -04, -05 and -09**, and RR-diagrams-03.
- **RR-diagrams-08 before RR-diagrams-01.** The escape method then has one home.
- **RR-diagrams-09 before RR-diagrams-02.** The fix is then made once instead of six times.
- **RR-static-readers-01 and open task 051** have one preferred fix, a real compilation for the readers.

## Work in other repositories

| Repository | Findings |
|------------|----------|
| timewarp-pele | RR-diagrams-01, -06, -07, -08 |
| timewarp-dev-tools | RR-static-readers-01 (larger fix); the 13 fixtures in RR-class-generator-01 |
| timewarp-nuru | RR-hosts-07 |
| timewarp-ganda | RR-hosts-06 (unused references), RR-hosts-09 (the walk's prompt files), and the audit check proposed in RR-hosts-01 |
| timewarp-architecture | RR-class-generator-03, RR-uml-dsls-07, RR-uml-dsls-12 |
| timewarp-muundo | RR-uml-dsls-11, RR-diagrams-07 |

## Ranking

Violations come first, then Opportunities. The order inside each table is by impact and by who is affected today.

### Violations with a produced trigger

| Rank | ID | Who is affected today |
|------|----|-----------------------|
| 1 | RR-hosts-01 | every published package |
| 2 | RR-static-readers-01 | DevTools users of ganda and amuru |
| 3 | RR-hosts-02 | everyone who trusts `verify-samples` as a check |
| 4 | RR-class-generator-02 | authors of class models in timewarp-architecture |
| 5 | RR-class-generator-01 | authors of class models with generated records; 14 test fixtures have the mistake |
| 6 | RR-static-readers-02 | DevTools drawings of models with conditions |
| 7 | RR-static-readers-03 | DevTools links, and hosts that list `Elements` |
| 8 | RR-static-readers-04 | DevTools, while a class model is being edited |
| 9 | RR-hosts-03 | whoever runs a release while nuget.org is down |
| 10 | RR-machine-dsl-01 | this repository's tests only; so are ranks 11 to 14 |
| 11 | RR-machine-dsl-02 | see rank 10 |
| 12 | RR-machine-dsl-03 | see rank 10 |
| 13 | RR-machine-dsl-05 | see rank 10 |
| 14 | RR-machine-dsl-04 | see rank 10 |
| 15 | RR-x-01 | no product today; the machine cannot be resumed |
| 16 | RR-machine-emit-01 | no product today; a region is lost |
| 17 | RR-machine-emit-04 | no product today; history is lost |
| 18 | RR-machine-emit-02 | no product today; an await never ends |
| 19 | RR-machine-read-02 | no product today; valid code is rejected |
| 20 | RR-machine-read-01 | no product today; false errors beside the real one |
| 21 | RR-machine-emit-06 | no product today; memory grows |
| 22 | RR-machine-emit-03 | no product today; a restored machine takes another path |

### Violations with a constructed trigger

No org repository has any of these triggers.

| Group | IDs, in order |
|-------|---------------|
| Code that org repositories or this repository's releases use | RR-uml-dsls-02, RR-hosts-04, RR-class-dsl-05, RR-uml-dsls-01, RR-static-readers-05, RR-static-readers-06, RR-class-generator-09, RR-machine-read-04, RR-machine-dsl-08, RR-machine-read-03, RR-diagrams-01, RR-uml-dsls-06, RR-uml-dsls-07 |
| Code that waits for a user (root cause 4) | RR-class-generator-10, RR-class-dsl-02, RR-class-dsl-01, RR-class-dsl-03, RR-class-dsl-04, RR-hosts-05, RR-uml-dsls-03, RR-uml-dsls-04, RR-uml-dsls-05, RR-diagrams-02, RR-diagrams-03, RR-diagrams-04 |

### Opportunities

| Rank | Group | IDs, in order |
|------|-------|---------------|
| 1 | Questions for the owner; they decide other work | RR-hosts-06, RR-class-generator-08, RR-uml-dsls-15, RR-diagrams-10 |
| 2 | Remove a cause of several findings | RR-machine-dsl-06, RR-class-dsl-07, RR-machine-read-05, RR-class-generator-04, RR-class-generator-03, RR-diagrams-07, RR-diagrams-08, RR-hosts-07 |
| 3 | Delete code, or replace a string with a type | RR-uml-dsls-08, RR-class-dsl-08, RR-class-generator-05, RR-uml-dsls-10, RR-class-generator-07, RR-class-generator-06, RR-class-dsl-06, RR-class-dsl-11, RR-hosts-08, RR-hosts-09, RR-machine-emit-08, RR-machine-emit-09, RR-diagrams-11, RR-machine-dsl-09 |
| 4 | Behavior nobody decided, or a cost nobody measured | RR-machine-emit-05, RR-x-02, RR-machine-read-09, RR-machine-read-06, RR-class-generator-11, RR-static-readers-09 |
| 5 | One owner for repeated code, or a better shape | RR-static-readers-08, RR-static-readers-07, RR-uml-dsls-11, RR-machine-emit-07, RR-machine-dsl-07, RR-class-dsl-09, RR-diagrams-09, RR-machine-read-07, RR-class-dsl-10, RR-uml-dsls-14, RR-hosts-10, RR-uml-dsls-12, RR-diagrams-06, RR-diagrams-05, RR-uml-dsls-09 |
| 6 | Documentation drift | RR-hosts-11, RR-x-03, RR-static-readers-10, RR-machine-read-08, RR-machine-dsl-10, RR-class-dsl-12, RR-uml-dsls-16, RR-diagrams-12 |

RR-machine-dsl-06 is an Opportunity, but it would replace ranks 10 to 14 of the first table. Decide it before anyone fixes those five one by one.

## For the challenge

- **Read again here, and the cited code matches the claim:** RR-hosts-01, RR-hosts-02, RR-hosts-03, RR-static-readers-01, RR-static-readers-02, RR-static-readers-03, RR-class-generator-01, RR-class-generator-02 (the location helper only, not its callers), RR-machine-dsl-01, and RR-machine-emit-01, -02, -04 and -06. This is the same model's second look, not a challenge.
- **All other findings** rest on their boundary file alone.
- **Findings that depend on compiler behavior nobody ran:** RR-machine-read-02, and one case in RR-machine-read-03.
- **Findings with a real design choice:** RR-x-01, RR-machine-dsl-06, RR-machine-emit-03 and RR-uml-dsls-12.
- **Reach statements** rest on text searches of the org's local `master` checkouts. A user on another branch or machine would not show up.

## Coverage

`coverage.md` does not change. This unit read more of files that were already listed. In other repositories it read the JSON-RPC session and client in timewarp-amuru, and searched the org's `master` checkouts for uses of `Restore` and the snapshot types.

Status: complete
