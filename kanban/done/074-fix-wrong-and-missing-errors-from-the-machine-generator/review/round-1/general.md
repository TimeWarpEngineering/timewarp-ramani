# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b390699c906785550f052bdd3d420f8b8910eac1..0182a857a61162be7bcfd1670090756b45cda286
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani/state-builder.submachine.cs:68

Opportunity (documentation drift caused by this change). The Scope (SM025) paragraph is the builder's statement of what submachines do not support. It lists deferral, invariants, doActivity and deep history over a submachine state, then ends with "shallow history is allowed". This change makes any history, shallow or deep, inside a machine used as a submachine SM025, and the paragraph does not say so. Trigger (produced): an author or agent reads this Design region to learn the scope. Impact: it disagrees with ramani-diagnostics.cs:101-102 and with the generator. Fix: add that history of either kind inside a machine used as a submachine is SM025, because an inactive submachine has no snapshot slot and a restore would lose the history. Also say that the allowed shallow history is the containing machine's history over a submachine state. Recurrence: none proposed for prose.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region says "Model is null when the chain cannot generate (SM022 or an SM012/SM023 read failure)". That is false: machine-chain-locator.cs builds and returns a model after a stopped read, and only NotGenerated (SM022) returns null. RR-machine-read-01 in task 057 quotes this sentence as one the locator does not follow. This change corrected the matching sentence in ramani-generator.submachines.cs:19-20 but not this one, so the two Design regions now contradict each other. Trigger (produced): reading the region as intent. Impact: a reader may again treat a null model as the only sign of a failed read, which is the mistake behind RR-machine-read-01. Fix: say that the model is null only for SM022 placement failures, and that a stopped read still returns a model with empty lists plus its error diagnostics, so callers must check the diagnostics. Recurrence: the new StoppedChildRead test pins the behaviour.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:119

Opportunity. The new SM032 has no entry in this file's Design catalogue, although the other diagnostics are described there with the reason for their severity. RR-machine-read-09 was an evidence gap about exactly this rule and said it would live beside SM024. Trigger (produced): looking up why SM032 exists or why it is a Warning. Impact: the catalogue is incomplete for the one id this change adds. Fix: add an SM032 Warning entry after SM024. It should say that a violation row (.OnViolation() or .On<InvariantViolated>()) on a state where neither it nor any state inside it declares an invariant can never fire, and that it is a Warning like SM024 because the machine still runs. Recurrence: none proposed for prose.

### M4 — Severity: nit — Status: open

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:394

Opportunity. The nested-invariant half of ViolationWithoutAnInvariantInTheSubtree_Should_WarnAndEmit can pass without testing anything. It asserts only that SM032 is absent and that there are no compiler errors. ReportUnraisedViolations returns early when the interpreter has any error, and a machine that is not emitted still compiles. Trigger (produced): a later edit to the shared Clean chain or to a rule makes this chain report a generator error. Impact: the test stays green while the descendant check is no longer exercised. I read the current chain as valid, so the test is meaningful today. Fix: also assert nestedRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem(), as the first half of the test does. Recurrence: that assertion.

## Reviewer notes

I read the full diff, the code it reaches, the task 057 source findings, and the recorded results.

False submachine errors (read-01): the skip sits after the submachine is marked as used and before the context and point checks. ReportFailedSubmachines then gives the containing machine SM022.

Behaviour check (read-03): async void method groups, generic instance and local calls, and file-local types are now SM012. The property pattern exemption covers only the matched member path, so a captured constant inside a subpattern is still found. Each form has a test.

Violation rows (read-04, read-09, dsl-08): .On<InvariantViolated>() now sets IsViolation, and a test checks that both spellings emit identical source. SM032 agrees with the emitters, which try the violated state's own rows and then its containers' rows, in both single-region and orthogonal machines. ExitVia on violation and fault rows is refused in the generator and in the run-time builder's Done().

Submachine history (emit-03): SM025 covers both history kinds inside a used submachine. Shallow history over a submachine state is still allowed. The history code in the submachine protocol emitter is not dead, because a machine that only declares entry or exit points still uses it.

Comments (read-08): the listed lines are corrected, but M1 to M3 remain. M4 is a weak test assertion.

Conclusion: the code is correct, with four small open findings and no bugs.
