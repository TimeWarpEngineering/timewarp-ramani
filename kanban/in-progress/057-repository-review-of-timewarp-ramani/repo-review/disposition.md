# Disposition

- Writer of every row: claude-opus-5-6 / 7699a2dd-eaf1-4f66-a911-fd734df08b51 (2026-12-26), written `opus-7699a2dd` in the tables
- Writer's independence: this session raised and challenged none of these findings. It runs the same model that raised
  all of them, which is not the preferred case. The challenges came from two other models, grok-4.7 (round 1) and
  gpt-6.3-astra (round 2).
- Basis: the `Verified` receipts the host recorded in `state.md`. The latest receipt for each finding counts.
- Snapshot: `b4d8a17c8`. The source checkout has moved since then, but only by this review's own files.

## Result

| Verdict | Count | IDs |
|---------|------:|-----|
| Accept | 88 | all rows not listed below |
| Revise | 9 | RR-machine-emit-03, RR-hosts-11, RR-static-readers-01, -03, -05, -06, -09, RR-uml-dsls-14, -16 |
| Escalate, `human`, open | 4 | RR-hosts-06, RR-class-generator-08, RR-uml-dsls-15, RR-diagrams-10 |
| Escalate, `fact`, settled here | 1 | RR-machine-read-02 |
| Reject | 0 | no challenge refuted a finding |
| **Total** | **102** | RR-uml-dsls-13 is merged into RR-class-dsl-07 and has no row |

Verification:

- **Not double-checked: 0.**
- **Correction not confirmed: 0.** All eleven findings that round 1 revised were checked again in round 2.
- **Not independently verified: 1,** RR-machine-read-02. Its only receipt says `Uncertain`.
- **Coverage is partial.** `coverage.md` lists what was sampled or skipped, mostly tests.

## How to read a verdict

- **Accept** means the claim holds as the boundary file or `synthesis.md` states it. A limit or a choice of fix in the
  rationale is part of the verdict.
- **Revise** means the text under [Corrected findings](#corrected-findings) replaces the earlier text.
- **Produced** means ordinary use can reach the defect. **Constructed** means that no org repository was found that does.
  A constructed finding is real, but by the org rule "we are the primary consumer" it does not justify a task alone. Fix
  it when a task already changes that code.
- **"Question N"** refers to [Questions for the owner](#questions-for-the-owner). A finding that waits for one is true.
  Only its fix is open.

## Method

- Read again in this session: the cited code of the nine revised findings, RR-machine-read-02 and -03, and the Violations
  RR-hosts-01 to -04, RR-machine-emit-01, -02, -04 and -06, RR-machine-dsl-01, RR-class-generator-01, RR-static-readers-02
  and -04, RR-uml-dsls-01 and -02, and RR-x-01. Also RR-machine-emit-05, RR-machine-dsl-06, RR-class-generator-05,
  RR-class-dsl-06 and -07, RR-hosts-09 and RR-x-02. For some of these it read only the main location.
- The other rows rest on their boundary file and the challenge receipt. Their line numbers come from there.
- No build, test or audit was run. One compiler check was run, for RR-machine-read-02.
- "No user" means none in the org's `master` checkouts on this machine.

Path prefixes:

| Prefix | Path |
|--------|------|
| `R/` | `source/timewarp-ramani/` |
| `GEN/` | `source/timewarp-ramani-generators/` |
| `E/` | `source/timewarp-ramani-generators/emitters/` |
| `C/` | `source/timewarp-ramani-classes/` |
| `CG/` | `source/timewarp-ramani-classes-generators-sources/` |
| `CGE/` | `source/timewarp-ramani-classes-generators/emitters/` |
| `J/` | `source/timewarp-ramani-taratibu/` |
| `D/` | `tools/dev-cli/` |
| `RO/` | `source/timewarp-ramani-roslyn/` |
| `DT/` | `source/timewarp-ramani-devtools/` |
| `I/` | `source/timewarp-ramani-interactions/` |
| `IP/` | `source/timewarp-ramani-interactions-pele/` |
| `U/` | `source/timewarp-ramani-usecases/` |
| `P/` | `source/timewarp-ramani-packages/` |

## Verdicts

R1 and R2 are challenge rounds 1 and 2.


### Machine code generation (`machine-emit`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-machine-emit-01 | Accept | opus-7699a2dd | Produced. `E/machine-emitter.orthogonal-enter-exit.cs:166` empties the region slot on exit, and `E/machine-emitter.orthogonal-fire.cs:239-255` runs the effect after that with nothing to put it back. **Waits for question 5:** putting the configuration back would fix this too. Otherwise use the finding's own fix, which also changes `IsEntryStillPending` and `CollectLeaves`. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-01) |
| RR-machine-emit-02 | Accept | opus-7699a2dd | Produced. `E/machine-emitter.lifecycle.cs:278-286` ends a restore without calling `Complete()`. Start and the pump both call it when the machine is completed. Fix: the same two lines in the restore tail. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-02) |
| RR-machine-emit-03 | Revise | opus-7699a2dd | Now constructed. See [the corrected text](#rr-machine-emit-03). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-03), [R2 Revise](challenge/round-2/rr-machine-emit-03.md) |
| RR-machine-emit-04 | Accept | opus-7699a2dd | Produced. `E/machine-emitter.enter-exit.cs:134-136` stores the leaf without the `IsComposite` guard that lines 127-132 emit only for machines with invariants. Fix: always emit the guard. It is right under either answer to question 5. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-04) |
| RR-machine-emit-05 | Accept | opus-7699a2dd | Produced, evidence gap. `E/machine-emitter.pump.cs:291-311` drops every signal still queued, and its comment is wrong for the caller's own signal. `tests/timewarp-ramani-tests/uml-conformance/deferral.cs:364-380` pins the drop. **Waits for question 5,** because it is part of the same rule. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-05) |
| RR-machine-emit-06 | Accept | opus-7699a2dd | Produced. `R/machine-mailbox.cs:161-174` disposes the registration only when it is called again. `Complete` and `Fail` do not. Fix: dispose it in both. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-06) |
| RR-machine-emit-07 | Accept | opus-7699a2dd | The orthogonal Design explains separate configuration and dispatch code, but not a second queue, abort and invariant switch. Fix: share only the parts that do not depend on the machine's shape. Do it after question 5, which changes the abort code. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-07) |
| RR-machine-emit-08 | Accept | opus-7699a2dd | `E/machine-emitter.activity.cs:93` is the only place that passes a waiter, and orthogonal machines cannot have a do-activity (SM026). The gain is less generated code. No speed gain is claimed. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-08) |
| RR-machine-emit-09 | Accept | opus-7699a2dd | `R/machine-mailbox.cs:148,159`: only tests read these members. Fix: delete `MaxConcurrentStepCount` and its counter. Making `QueuedCount` internal needs `InternalsVisibleTo` for the test project. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-emit-09) |

### Machine reading (`machine-read`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-machine-read-01 | Accept | opus-7699a2dd | Produced. A stopped read returns empty arrays (`GEN/interpreter/machine-interpreter.cs:131-134`), and the locator still builds a model from them. The containing machine then gets false SM017 errors. Fix: skip the point and context checks when the child already has an error. Both sessions reject returning a null model. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-01) |
| RR-machine-read-02 | Escalate | opus-7699a2dd | Reason: `fact`. The challenge could not settle it. A compiler check in this session supports it. See [the outcome](#rr-machine-read-02). | [R1 Uncertain](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-02) |
| RR-machine-read-03 | Accept | opus-7699a2dd | Constructed. Accepted with all four cases. Round 1 left the property pattern open, and round 2 confirmed it with a compiler check. Limit on the fix: exempt only the member path being matched, so that a real capture inside a subpattern is still found. | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-03), [R2 Uphold](challenge/round-2/rr-machine-read-03.md) |
| RR-machine-read-04 | Accept | opus-7699a2dd | Constructed. `GEN/interpreter/machine-interpreter.transitions.cs:66-69` does not set `IsViolation` for `.On<InvariantViolated>()`, and the run-time builder treats it as a violation row. Fix: set it there. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-04) |
| RR-machine-read-05 | Accept | opus-7699a2dd | The two sides already disagree: an enum alias is one state in `Build()` and an SM023 error in the generator. Fix: one table of ill-formed chains, run through both. Merging the two implementations is not accepted as a first step. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-05) |
| RR-machine-read-06 | Accept | opus-7699a2dd | `GEN/ramani-generator.cs:52-63` passes one array to one output, and an `ImmutableArray` compares by reference. Fix: `SelectMany`, plus a caching test. The time it costs was not measured. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-06) |
| RR-machine-read-07 | Accept | opus-7699a2dd | Two `EquatableArray` copies differ in null handling (`GEN/models/equatable-array.cs:31-36`). Fix: link the three model files from the Sources project, and keep one copy of each interpreter helper. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-07) |
| RR-machine-read-08 | Accept | opus-7699a2dd | Documentation drift. The Purpose list ends at SM030 although SM031 exists, and the SM014 text contradicts `ReportDeadDeferrals`. Fix: correct the comments and delete the id lists. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-08) |
| RR-machine-read-09 | Accept | opus-7699a2dd | Evidence gap. A fault row that can never run gets a warning (`GEN/interpreter/machine-interpreter.activities.cs:103-117`), and a violation row does not. Decided here: add the matching warning, because the two cases are alike and no Design region allows the second. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-read-09) |

### Machine DSL and trace coverage (`machine-dsl`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-machine-dsl-01 | Accept | opus-7699a2dd | Produced. `R/trace-coverage.walk.cs:28-31` matches an internal transition only when its source is an end state, which an active composite never is. **Waits for question 6.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-01) |
| RR-machine-dsl-02 | Accept | opus-7699a2dd | Produced. `R/trace-coverage.explain.cs:58` reads history once, before the step, but exit code changes it during the step. **Waits for question 6.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-02) |
| RR-machine-dsl-03 | Accept | opus-7699a2dd | Produced. `R/trace-coverage.explain.cs:62-86` places earlier violations before the signal only, and a Started step returns before looking at violations. The emitted code checks them after dispatch as well. **Waits for question 6.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-03) |
| RR-machine-dsl-04 | Accept | opus-7699a2dd | Produced. `R/trace-coverage.explain.cs:274-283` drops a less specific fault row even when the more specific one has a false guard, so it can credit a row that did not run. **Waits for question 6.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-04) |
| RR-machine-dsl-05 | Accept | opus-7699a2dd | Produced. `R/trace-coverage.cs:185-188` counts entry point transitions that this machine's own steps can never exercise. The other two cases also hold. **Waits for question 6.** The entry point case needs a rule under either answer. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-05) |
| RR-machine-dsl-06 | Accept | opus-7699a2dd | `R/trace-coverage*.cs` repeats dispatch, history, invariant and fault rules, and the five findings above are places where it is wrong. The Design (`R/trace-coverage.cs:10-13`) rejected exact reporting before these defects were known. The claim is accepted. The change reverses a recorded decision, so it is **question 6.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-06) |
| RR-machine-dsl-07 | Accept | opus-7699a2dd | The target is held as loose fields in three builders, and a comment says that exactly one is set (`R/transition-declaration.cs`). The generator already has a closed type for the same fact. Fix: one internal closed type. The public builders keep their methods. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-07) |
| RR-machine-dsl-08 | Accept | opus-7699a2dd | Constructed. `R/transition-builder.cs:228` and `GEN/interpreter/machine-interpreter.transitions.cs:262` do not test the exit point. Fix: test it in both, for violation and fault rows. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-08) |
| RR-machine-dsl-09 | Accept | opus-7699a2dd | Accepted for `Constraint.ElseName` and `DeclaredRefusal.IsRefuseOthers`, which nothing reads. The other members are read by tests and mirror the UML model, so they stay. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-09) |
| RR-machine-dsl-10 | Accept | opus-7699a2dd | Documentation drift in five places, all confirmed. Fix: correct them. The `trace-coverage.explain.cs` text may go away with question 6. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-machine-dsl-10) |

### Class generator (`class-generator`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-class-generator-01 | Accept | opus-7699a2dd | Produced. `CG/validators/generator-model-validator.cs:250-262` checks for duplicates and never compares a member with its class, so the record fails with CS0542. Fix: report CM007 in both validators, reserved record names included. The challenger wrote: "Skip rewriting the uncompiled text fixtures." Accepted, except for a fixture that the new rule makes fail. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-01) |
| RR-class-generator-02 | Accept | opus-7699a2dd | Produced. `CG/models/location-info.cs:9` uses the whole node, and a fluent call's node starts at the start of the chain. Fix: start at the method name, as `CallLocation` does in the machine reader. Pointing to a single argument can wait. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-02) |
| RR-class-generator-03 | Accept | opus-7699a2dd | The one consumer excludes the shipped files and rewrites each one to `.g.cs` with a header. Fix: do that when the package is packed. Do not put the header in the source files, because it would turn off this repository's analyzers. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-03) |
| RR-class-generator-04 | Accept | opus-7699a2dd | Nothing compares the two rule sets. Fix, first step: one table of bad models run through both sides and compared by rule id. Moving the rules into shared files is a later choice. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-04) |
| RR-class-generator-05 | Accept | opus-7699a2dd | Accepted with the original fix: parse once and keep the bounds, with the text for messages. Round 1 proposed to "make Classify and IsSingle use the same rule as IsOptional". Round 2 refuted that, because `1` is single but not optional. The parsing copies are produced. The `0` against `0..0` difference is constructed. | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-05), [R2 Uphold](challenge/round-2/rr-class-generator-05.md) |
| RR-class-generator-06 | Accept | opus-7699a2dd | `CGE/class-model-emitter.cs:446-492`: C# does not need a base record first, and a cycle is rejected (CM003) before this code runs. Fix: delete `Order` and `Visit`. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-06) |
| RR-class-generator-07 | Accept | opus-7699a2dd | `CG/diagnostics/class-model-diagnostics.cs:197-215` finds a descriptor by its id text, and an unknown id silently becomes CM010. Fix: keep the descriptor in `DiagnosticInfo`, and use enums for the two kinds. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-07) |
| RR-class-generator-08 | Escalate | opus-7699a2dd | Reason: `human`. The facts are upheld: every class model in timewarp-architecture turns records off. **Question 2.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-08) |
| RR-class-generator-09 | Accept | opus-7699a2dd | Constructed. `CG/interpreter/class-model-interpreter.cs:426-443` ignores argument names. Fix: look up by name, then by position. RR-class-dsl-08 comes first and removes the seven-argument case. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-09) |
| RR-class-generator-10 | Accept | opus-7699a2dd | Constructed. Three run-time names are emitted without `global::`, although the Design (`CGE/class-model-emitter.cs:23-24`) says they have it. Fix: add it, and report CM010 for a name the generated file cannot see. The second part depends on question 2. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-10) |
| RR-class-generator-11 | Accept | opus-7699a2dd | `source/timewarp-ramani-classes-generators-sources/readme.md:73` promises caching that a line inserted above the chain defeats. Fix: correct the readme. Change the pipeline only if a measurement shows a real cost. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-generator-11) |

### Class DSL (`class-dsl`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-class-dsl-01 | Accept | opus-7699a2dd | Constructed. `C/class-builder.cs:87-91` returns an operation builder without recording it, and the generator still emits the operation. Fix: throw in `Complete()`, and report CM010 in the generator. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-01) |
| RR-class-dsl-02 | Accept | opus-7699a2dd | Constructed. `C/definition-validator.cs:203-206` counts compositions by exact type name and misses inherited ones. Fix: count over the class and its generals, in both validators. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-02) |
| RR-class-dsl-03 | Accept | opus-7699a2dd | Constructed. `C/instance-reader.cs:77-79` returns an empty collection for a back-reference, so an invariant can fail or pass wrongly. Fix: state the limit in the validator Design and the glossary. More depends on question 2. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-03) |
| RR-class-dsl-04 | Accept | opus-7699a2dd | Constructed. `C/object-model-validator.cs:236-242` compares simple names. Fix now: `ModelTypes.Bare` for the `global::System.` prefix. A model identity on `IModelRecord` depends on question 2. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-04) |
| RR-class-dsl-05 | Accept | opus-7699a2dd | Constructed. `C/profiles/stereotype-reader.cs:141` keeps only public static methods before it looks at the attribute. Fix: report both misses in the generator, not at run time. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-05) |
| RR-class-dsl-06 | Accept | opus-7699a2dd | The claim is accepted, and the challenger's fix is overruled. See [the reason](#rr-class-dsl-06). | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-06) |
| RR-class-dsl-07 | Accept | opus-7699a2dd | `C/class-model-builder.cs:254-267` collects every error and throws the first. It also covers RR-uml-dsls-13, the same defect in the other three builders. Fix: put every error message in the exception. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-07) |
| RR-class-dsl-08 | Accept | opus-7699a2dd | `C/class-model-builder.cs:125-186`: the full overloads already have defaults, so these six serve only old call shapes. Fix: delete them and the generator's seven-argument rule, and write `configure:` in the three places that pass it by position. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-08) |
| RR-class-dsl-09 | Accept | opus-7699a2dd | `C/definition-validator.cs:119-146`, `:305-322` and `C/operation-rules.cs:181-204` build three different member lists, so some clashes with inherited members are missed. Fix: one list on `ClassHierarchy`. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-09) |
| RR-class-dsl-10 | Accept | opus-7699a2dd | The repetition is confirmed. Of the two fixes, the smaller is accepted: one internal helper for the list and the completed check. The public builder types stay separate. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-10) |
| RR-class-dsl-11 | Accept | opus-7699a2dd | Accepted in part. Delete `InstanceName` and `IsConstrained`, and make the validators internal. Keep the three `Multiplicity` members, which RR-class-generator-05 needs. Keep `Metaclass.Operation`, which `CommandProfile` requires. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-11) |
| RR-class-dsl-12 | Accept | opus-7699a2dd | Documentation drift. Fix: correct the first two texts. The third becomes true with RR-class-dsl-06. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-class-dsl-12) |

### Hosts, release and samples (`hosts`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-hosts-01 | Accept | opus-7699a2dd | Produced, and the most serious finding. `.github/workflows/workflow.yml:51-56` gives the only job `id-token: write` for every event. Fix: a separate release job is the only one with that permission. Limit: this does not stop a pushed branch that edits the workflow file itself. Only a GitHub environment named in the NuGet policy does. That policy was not checked. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-01) |
| RR-hosts-02 | Accept | opus-7699a2dd | Produced. `D/endpoints/verify-samples-command.cs:27-32` prints success and does nothing else. Fix: publish the AOT sample, run it, and return its exit code. The command must stay, because `ganda repo audit` requires its name. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-02) |
| RR-hosts-03 | Accept | opus-7699a2dd | Produced. `D/endpoints/workflow-command.release.cs:128-131` reports every failed check as "version already released". Fix: use `FormatAbortReason`, which the pinned package already has. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-03) |
| RR-hosts-04 | Accept | opus-7699a2dd | Constructed. The push `paths` list omits `readme.md`, `third-party-notices.md` and `assets/**`, which `.tools/timewarp/dev-cli/dev.jsonc:11` lists as build paths. Fix: `paths-ignore: ['kanban/**']`. It is one line in the file that RR-hosts-01 changes. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-04) |
| RR-hosts-05 | Accept | opus-7699a2dd | Constructed. With a do-activity, `Send` returns before the step ends, so `J/machine-journal.cs:187-232` writes too early. Fix: refuse such a machine in the constructor. Not needed if question 1 ends in deletion. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-05) |
| RR-hosts-06 | Escalate | opus-7699a2dd | Reason: `human`. The facts are upheld: ganda references the package and uses none of its types. **Question 1.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-06) |
| RR-hosts-07 | Accept | opus-7699a2dd | The same three release files exist in other repositories, and this copy has no attestation step. Fix: move the shared steps into `TimeWarp.Nuru.DevCli`. That work belongs to timewarp-nuru. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-07) |
| RR-hosts-08 | Accept | opus-7699a2dd | `D/endpoints/workflow-command.release-publish.cs:129` scans again for unexpected packages after `VerifyPackageSet` has already done so. Fix: remove the second `AssertNuGetOrgPush` call and the repeated scan. The id guard in `AssertPublicNupkg` stays. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-08) |
| RR-hosts-09 | Accept | opus-7699a2dd | Both files are still there, and `.gitignore:441` covers only `oracle-*.log`. Fix: delete both files, and ignore `oracle-*.prompt.md`. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-09) |
| RR-hosts-10 | Accept | opus-7699a2dd | The repetition is confirmed. The stage CSS also misses the object and package diagrams (`samples/ramani-blazor-demo/components/DiagramStage.razor.css:88-101`). Fix now: the two selectors. The shared page depends on question 4. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-10) |
| RR-hosts-11 | Revise | opus-7699a2dd | See [the corrected text](#rr-hosts-11). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-hosts-11), [R2 Revise](challenge/round-2/rr-hosts-11.md) |

### Static readers and DevTools (`static-readers`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-static-readers-01 | Revise | opus-7699a2dd | See [the corrected text](#rr-static-readers-01). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-01), [R2 Revise](challenge/round-2/rr-static-readers-01.md) |
| RR-static-readers-02 | Accept | opus-7699a2dd | Produced. `RO/classes/class-model-conversion.cs:130-144` rebuilds an operation with parameters and return type only. Fix: add the marker in `ToClassDb`. The larger fix, which changes the writer's input, is not needed for this defect. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-02) |
| RR-static-readers-03 | Revise | opus-7699a2dd | See [the corrected text](#rr-static-readers-03). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-03), [R2 Revise](challenge/round-2/rr-static-readers-03.md) |
| RR-static-readers-04 | Accept | opus-7699a2dd | Produced. `RO/objects/object-model-chain-reader.cs:45-61` tests only for a missing model and ignores the diagnostics it was given. Fix: report the first of them. RMR007 stays for a chain that really cannot be followed. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-04) |
| RR-static-readers-05 | Revise | opus-7699a2dd | Constructed. See [the corrected text](#rr-static-readers-05). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-05), [R2 Revise](challenge/round-2/rr-static-readers-05.md) |
| RR-static-readers-06 | Revise | opus-7699a2dd | Now an Opportunity. See [the corrected text](#rr-static-readers-06). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-06), [R2 Revise](challenge/round-2/rr-static-readers-06.md) |
| RR-static-readers-07 | Accept | opus-7699a2dd | No test compares the statements of the three writers. Fix: one test that compares them with behavior text left out. Merging writers can wait. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-07) |
| RR-static-readers-08 | Accept | opus-7699a2dd | `RO/replay/interaction-replay.cs:36-108` and two more tables switch on method names. They are complete today, and nothing keeps them so. Fix: one reflection test, with `Build` left out. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-08) |
| RR-static-readers-09 | Revise | opus-7699a2dd | See [the corrected text](#rr-static-readers-09). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-09), [R2 Revise](challenge/round-2/rr-static-readers-09.md) |
| RR-static-readers-10 | Accept | opus-7699a2dd | Documentation drift, confirmed. Fix: correct the comments and both readmes, and add the three missing usings. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-static-readers-10) |

### UML DSLs (`uml-dsls`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-uml-dsls-01 | Accept | opus-7699a2dd | Constructed. `U/definition-validator.graphs.cs:45-48` draws an extend from the extension to the extended case, and a run goes the other way. Fix: turn the edge round and change the test that pins it. Keep the visiting set and let it throw. The boundary file wanted it removed. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-01) |
| RR-uml-dsls-02 | Accept | opus-7699a2dd | Constructed. `P/definition-validator.cs:160-177` uses declared edges only, and `P/package-conformance.cs:297-302` adds inherited ones. Fix: build the PK005 graph from `AllowedTargets`, and keep each edge's `allowCycle` mark. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-02) |
| RR-uml-dsls-03 | Accept | opus-7699a2dd | Constructed. `I/interaction-trace.cs:128-136` plays `neg` and `critical` like any other fragment. Fix: skip `neg`, play `critical` like `alt`, and list every operator. Depends on question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-03) |
| RR-uml-dsls-04 | Accept | opus-7699a2dd | Constructed. `I/definition-validator.messages.cs:205-235` knows only `alt` as exclusive. Fix: one check for "can happen in the same run". Depends on question 3, and comes after RR-uml-dsls-08. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-04) |
| RR-uml-dsls-05 | Accept | opus-7699a2dd | Constructed. `I/interaction-builder.fragments.cs:46` accepts any operator, and the trace then drops operands. Fix: a smaller enum without `Ref`, and an "else" that is a property instead of a text. Depends on question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-05) |
| RR-uml-dsls-06 | Accept | opus-7699a2dd | Constructed. `I/interaction-builder.cs:112-126` and `U/use-case-model-builder.cs:98-102` store unknown names and repeats without a check. Fix: refuse them, with one failing test for each. The interaction half depends on question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-06) |
| RR-uml-dsls-07 | Accept | opus-7699a2dd | Constructed. `I/definition-validator.cs:34-39` leaves collaborators out of the default catalog. The challenger's smaller fix is accepted: add them, as `Play` does. Making three public methods internal is not needed for this. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-07) |
| RR-uml-dsls-08 | Accept | opus-7699a2dd | Only tests call `SequenceDiagram.Emit`. Fix: move the activation tests to the Pele writer, then delete the Mermaid writer. It does not wait for question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-08) |
| RR-uml-dsls-09 | Accept | opus-7699a2dd | The trace, both writers and both validators rebuild the order from four lists (`I/interaction-definition.cs:89-99`). The better shape is accepted, but only once there is a user. Depends on question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-09) |
| RR-uml-dsls-10 | Accept | opus-7699a2dd | IN005 cannot be reached through the public builder, and nothing in Interactions or Packages reports a warning. Fix: delete them. Use cases keep their severity, because UC008 is a warning. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-10) |
| RR-uml-dsls-11 | Accept | opus-7699a2dd | `P/package-violation.cs:7` carries no evidence, so Muundo calls the check once for each edge. Fix: add the `ObservedDependency`. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-11) |
| RR-uml-dsls-12 | Accept | opus-7699a2dd | The facts are upheld: 120 reasons, 16 refusals and one loop live outside the DSL. Decided here: add only `because:` on `Depends`. The other two words would serve a single model, so the refusal table and the loop stay as they are. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-12) |
| RR-uml-dsls-14 | Revise | opus-7699a2dd | See [the corrected text](#rr-uml-dsls-14). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-14), [R2 Uphold](challenge/round-2/rr-uml-dsls-14.md) |
| RR-uml-dsls-15 | Escalate | opus-7699a2dd | Reason: `human`. The facts are upheld: no other repository references the package. **Question 3.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-15) |
| RR-uml-dsls-16 | Revise | opus-7699a2dd | See [the corrected text](#rr-uml-dsls-16). | [R1 Revise](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-uml-dsls-16), [R2 Uphold](challenge/round-2/rr-uml-dsls-16.md) |

### Diagrams (`diagrams`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-diagrams-01 | Accept | opus-7699a2dd | Constructed. `IP/sequence-diagram-writer.cs:269,329,412` passes guards and notes to Pele unescaped, and Pele reads some words as tags. Fix: escape them first, in the place RR-diagrams-08 gives. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-01) |
| RR-diagrams-02 | Accept | opus-7699a2dd | Constructed. Each component pins `--pele-font` to Arial, and that wins over `RenderOptions.FontFamily`. Fix: use the caller's font when it is set. Do it after RR-diagrams-09, so it is one change. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-02) |
| RR-diagrams-03 | Accept | opus-7699a2dd | Constructed. `IP/sequence-diagram-writer.cs:51` shows the class name alone. Fix: draw `name : Class`, as the object diagram does. Depends on question 3. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-03) |
| RR-diagrams-04 | Accept | opus-7699a2dd | Constructed. `source/timewarp-ramani-pele/statement-writer.text.cs:207` leaves out the containing type. Fix: include it. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-04) |
| RR-diagrams-05 | Accept | opus-7699a2dd | Without `DescribeBehavior`, every guard and behavior is drawn as an ellipsis (`source/timewarp-ramani-pele/statement-writer.text.cs:168-173`). The fix is either a generated label table or removing the run-time path. **Waits for question 4.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-05) |
| RR-diagrams-06 | Accept | opus-7699a2dd | No adapter sets `AccTitle`, and setting it would give two diagrams on one page the same id. Fix: an `aria-label` in Pele, then the model name in each adapter. The first part belongs to timewarp-pele. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-06) |
| RR-diagrams-07 | Accept | opus-7699a2dd | Seven copies of `PinFont` each list all 20 render options, so a new option is lost in every copy. Fix: Pele defaults to Arial when no measurer is given, then all copies go. The first part belongs to timewarp-pele. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-07) |
| RR-diagrams-08 | Accept | opus-7699a2dd | The copies already differ: one escapes `ﬂ` and one does not. Fix: two public methods in Pele, then delete the copies. The generator keeps its own, because it cannot reference Pele. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-08) |
| RR-diagrams-09 | Accept | opus-7699a2dd | The six components differ only in types, the `Render` call and a CSS class. Fix: one generic base component. It is worth doing even before question 4, unless that answer deletes the package. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-09) |
| RR-diagrams-10 | Escalate | opus-7699a2dd | Reason: `human`. The facts are upheld: only the demo uses the Blazor package, and nothing calls the overlay of observed edges. **Question 4.** | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-10) |
| RR-diagrams-11 | Accept | opus-7699a2dd | CM005 and UC001 already reject these models at `Build`, so the guards could only hide a later defect by leaving out a line. Fix: delete them. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-11) |
| RR-diagrams-12 | Accept | opus-7699a2dd | Documentation drift: 17 lines cite tasks of another repository, and one names a test that does not exist. Fix: correct the three wrong sentences, and name the repository or drop the number. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-diagrams-12) |

### Across boundaries (`x`)

| ID | Verdict | Writer | Rationale and source | Challenge |
|----|---------|--------|----------------------|-----------|
| RR-x-01 | Accept | opus-7699a2dd | Produced. Exit moves `State` to the parent (`E/machine-emitter.enter-exit.cs:155-158`), `AbortStep` leaves it there, and `Restore` refuses it (`E/machine-emitter.hierarchy.cs:79-82`). The claim is accepted. The fix changes a rule that the Design states, so it is **question 5.** No product stores such a configuration today. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-x-01) |
| RR-x-02 | Accept | opus-7699a2dd | Evidence gap. `R/machine-mailbox.cs:441-466` stops the pump and does not touch a running activity. Decided here: cancel the active activities when the pump fails. The machine can no longer leave the state, so nothing else would stop them. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-x-02) |
| RR-x-03 | Accept | opus-7699a2dd | Documentation drift. `RO/readme.md:45` promises the build's diagnostics, but the reader does not run the rules that compare machines. Fix: correct both texts. Sharing those rules waits until a product uses submachines. | [R1 Uphold](challenge/round-1/grok-01a2a300-2c94-7493-9447-2f8b8c74e34e.md#RR-x-03) |

## Corrected findings

These texts replace the boundary text of the nine `Revise` rows.

### RR-machine-emit-03

**Violation, constructed.** A restored machine can take another path than the original, because the history of an inactive submachine is not in the snapshot.

- **Location:** `E/machine-emitter.submachine-states.cs:167-180` writes a slot only for an active submachine. `E/machine-emitter.submachine-protocol.cs:240-250` does not clear history when the submachine ends.
- **Trigger:** the submachine is left while it remembers a substate other than its default. The machine is saved and restored. A later transition then enters by history, before another exit overwrites the memory.
- **What changed:** entering the submachine the default way is not affected. The first text said it was.
- **Fix:** report SM025 for history inside a submachine. This is the smallest fix, and no product uses a submachine. If one needs the combination, write the slot instead, and change the restore checks with it.
- **Recurrence:** a generator test for the SM025 case.

### RR-hosts-11

**Opportunity (documentation drift).** One example does not compile, and several texts do not match the code.

| Text | Correction |
|------|------------|
| `documentation/refusals-and-exhaustiveness.md:51` | the property is `MachineStepOutcome`, not `Outcome` |
| `third-party-notices.md:10-16` | add `TimeWarp.Ramani.Packages.Pele` and `TimeWarp.Ramani.Roslyn`, which reference Pele directly; Blazor gets it only through the adapters |
| `J/signal-record.cs:7-13` | restore does read deferred signals, so renaming a signal type can break a restore when the host's reader does not know the old name |
| `J/machine-journal.cs:63-64` | Taratibu now has a `FileJournal` |
| `J/machine-journal-json-context.cs:6` | ganda has no `TaskWorkFileJournal` |
| `samples/ramani-blazor-demo/task-phase-model.cs:7-8` | say that drawing does not need the generator, although the generator does run |
| `samples/ramani-blazor-demo/components/DiagramStage.razor:6` | name the object model and package pages too |

- **Fix:** correct the texts. The three `J/` rows are not needed if question 1 ends in deletion.
- **Recurrence:** a test that compiles the documentation example.

### RR-static-readers-01

**Violation, produced.** DevTools cannot draw a machine that names a static method from another file.

- **Location:** `DT/ramani-source-compilation.cs:105-130` compiles one file and adds empty stand-ins for missing types. `GEN/interpreter/machine-interpreter.arguments.cs:225-247` needs the real method.
- **Reach:** the product machines in ganda and amuru both do this, so neither can be drawn. In ganda it affects effects, entries and guards. In amuru it affects do-activities.
- **What changed:** a lambda that calls such a method is not affected. The count of 29 in the first text was too low and is withdrawn. No new count is given.
- **Fix:** give the readers a real compilation of the project. Open task 051 has the same preferred fix.
- **Recurrence:** test fixtures that spread one machine over two files.

### RR-static-readers-03

**Violation, produced.** `Elements` includes calls that are not Ramani calls, and DevTools can link a state to a reference instead of its declaration.

- **Location:** `RO/replay/chain-elements.cs:46-53` accepts any call on a lambda parameter, such as `log.Add("opened")`. `DT/readers/ramani-diagram-model-reader.cs:37-45` does not list `Submachine` as a declaring kind.
- **What changed:** collecting calls that refer to an element is intended, and the Design says so. `Initial` is such a reference, not a declaration.
- **Fix:** accept only calls to Ramani builder methods, and let a declaration win over a reference.
- **Recurrence:** a reader test with `.Initial(X)` before `.Submachine(X)`, and one with a `log.Add` call.

### RR-static-readers-05

**Violation, constructed.** When a configure lambda mixes calls with other statements, the object reader drops the other statements without a diagnostic.

- **Location:** `RO/objects/object-model-chain-reader.cs:140-146`.
- **What changed:** a lambda with only unsupported statements already gets RMR005. The first fix, sharing the walk of `ChainReplayer`, does not work, because the object reader reads `Slot` and `Link` in its own way.
- **Fix:** report RMR005 for each statement that is not a call, and keep the rest of the reader.
- **Recurrence:** a test with a slot next to an `if` that adds a link.

### RR-static-readers-06

**Opportunity (documentation drift).** The reader follows three helper members, and its readme promises four.

- **Location:** `RO/classes/class-model-argument.cs:22,37-54`; `RO/readme.md:68`.
- **What changed:** the Design asks only for an upper limit, and no code or test needs four. So the readme is wrong, not the code.
- **Fix:** write three in the readme. Round 1 suggested one more loop step instead. That would also be correct, but nobody needs the fourth step.
- **Recurrence:** none proposed for prose.

### RR-static-readers-09

**Opportunity.** When a file matches several DevTools readers, each of them compiles the file and reads every chain again.

- **Location:** `DT/readers/ramani-diagram-model-reader.cs:68-76`; `RO/ramani-model-reader.cs:45-85`.
- **What changed:** a file that matches one reader has no repeated compilation. A `RamaniModelKind` parameter alone would not help.
- **Fix:** share the compilation and its readings between the readers, then filter by kind. Do it as part of RR-static-readers-01, not alone.
- **Limit:** the time was not measured.

### RR-uml-dsls-14

**Opportunity.** Three builders each have a copy of the same identifier check.

- **Location:** `I/interaction-builder.cs:371`; `U/use-case-model-builder.cs:200`; `P/package-model-builder.cs:135`.
- **What changed:** `C/csharp-names.cs` is not a replacement, because it also rejects C# keywords. A lifeline named `class` is legal today.
- **Fix:** link one internal source file with the ASCII check into the three projects. The four public diagnostic records stay where they are.

### RR-uml-dsls-16

**Opportunity (documentation drift).** Three Design regions do not match the code.

| Text | Correction |
|------|------------|
| `I/uml/execution-specification.cs:7` | the Mermaid writer restores the open bars at each later `alt` operand; this text goes away if RR-uml-dsls-08 deletes that writer |
| `I/uml/interaction-operator.cs:13` | a break replaces the rest of the enclosing operand, and a loop still runs its later rounds |
| `U/use-case-trace.cs:13` | UC002 checks extends in the opposite direction to a run, so it can miss a cycle; the visiting set matters for built models too |

- **What changed:** the first text said that no code can skip `Build`. A test does, through internal access.
- **Fix:** correct the first two. The third is corrected together with RR-uml-dsls-01.

## Other outcomes

### RR-machine-read-02

- **Question:** does `.Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")` resolve to one method while `State` does not exist yet?
- **Check:** a small in-memory compilation with Roslyn 5.9.0 and stand-in types that have the same two `Refuse` overloads. Nothing was written to the repository.
- **Result:** the compiler returns no symbol and two candidates, `Refuse<Stop>(string)` and `Refuse<Stop>(Func<Ctx, string>)`. `ResolveCall` (`GEN/interpreter/machine-interpreter.cs:312-326`) then returns null, and `GEN/interpreter/machine-interpreter.dispatch.cs:77-91` reports "is not a Ramani builder call" and stops. The same lambda on `RefuseOthers`, which has one overload, returns one candidate and works.
- **Outcome:** the claim holds. The fix is the one in the boundary file: when several candidates fit, a lambda selects the overload that takes a delegate.
- **Limits:** the generator itself was not run, and this session uses the raiser's model. So this is evidence, not an independent verification. A task for it should start with a failing generator test. No product uses this overload today.

### RR-class-dsl-06

- **Claim, accepted:** OM009 is an `Error`, and `ObjectModelBuilder.Build` keeps the model anyway through a special case for its id.
- **The challenger's fix:** "Document the exception. Do not downgrade OM009 to Warning."
- **Decision:** make OM009 a `Warning`, as the boundary file proposed. `C/conformance-severity.cs` defines `Error` as "The model is rejected" and `Warning` as "The model is usable", with the finding on `Diagnostics`. The second is what happens. The change also deletes the special case instead of explaining it.
- **Cost:** one assertion in `tests/timewarp-ramani-classes-tests/objects/ledger-objects.cs:38` changes.

## Questions for the owner

Questions 1 to 4 ask who a package is for. The review can show that nothing uses it, but not what is planned. Questions 5 and 6 would change a rule that a Design region states today.

| # | Question | Recommended answer | Findings that depend on it |
|---|----------|--------------------|----------------------------|
| 1 | Is any product going to use the journal adapter, `TimeWarp.Ramani.Taratibu`? | No: delete it. ganda references it and uses none of its types. | RR-hosts-06, RR-hosts-05, three rows of RR-hosts-11 |
| 2 | Is a product going to use the generated class records and object models? | Keep them, and write the intended use in the Design of `class-model-generator.cs`. Until there is a user, make only the small fixes. | RR-class-generator-08, part of RR-class-generator-10, RR-class-dsl-03 and RR-class-dsl-04 |
| 3 | Is a product going to use the interaction DSL, `TimeWarp.Ramani.Interactions`? | Keep it, record the intended use, and make only deletions until there is a user. | RR-uml-dsls-15, -03, -04, -05, -09, half of -06, RR-diagrams-03 |
| 4 | Who is `TimeWarp.Ramani.Blazor` for, and should the overlay of observed package edges stay? | Record the intended user, and delete the overlay unless Muundo's page will use it. | RR-diagrams-10, RR-diagrams-05, part of RR-hosts-10 |
| 5 | When a step fails, should the machine go back to the configuration it had before the step? | Yes. A flat machine already does this, and a restore from the journal gives the same result, because a failed step has no row. Restart a do-activity that the exit stopped, as `Restore` does. Keep queued signals that did not come from the failed step. | RR-x-01, RR-machine-emit-01, RR-machine-emit-05 |
| 6 | Should a machine report which transitions it fired, so that `TraceCoverage` no longer has to work them out? | Yes, only while an observer is attached. Five defects come from working them out, and only this repository's tests use the class. If the answer is no, fix the five one by one. | RR-machine-dsl-01 to -06 |

For question 5, exit behaviors that have already run are not undone. That is also true for a flat machine today.

No debate or ballot was started. The four `human` rows stay open until the owner answers, and recommendations can be written without the answers.

Status: complete
