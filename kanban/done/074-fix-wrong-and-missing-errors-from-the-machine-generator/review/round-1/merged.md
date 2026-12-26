# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b390699c906785550f052bdd3d420f8b8910eac1..0182a857a61162be7bcfd1670090756b45cda286
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani/state-builder.submachine.cs:68

Opportunity (documentation drift caused by this change). The Scope (SM025) paragraph is the builder's statement of what submachines do not support. It lists deferral, invariants, doActivity and deep history over a submachine state, then ends with "shallow history is allowed". This change makes any history, shallow or deep, inside a machine used as a submachine SM025, and the paragraph does not say so. Trigger (produced): an author or agent reads this Design region to learn the scope. Impact: it disagrees with ramani-diagnostics.cs:101-102 and with the generator. Fix: add that history of either kind inside a machine used as a submachine is SM025, because an inactive submachine has no snapshot slot and a restore would lose the history. Also say that the allowed shallow history is the containing machine's history over a submachine state. Recurrence: none proposed for prose.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region says "Model is null when the chain cannot generate (SM022 or an SM012/SM023 read failure)". That is false: machine-chain-locator.cs builds and returns a model after a stopped read, and only NotGenerated (SM022) returns null. RR-machine-read-01 in task 057 quotes this sentence as one the locator does not follow. This change corrected the matching sentence in ramani-generator.submachines.cs:19-20 but not this one, so the two Design regions now contradict each other. Trigger (produced): reading the region as intent. Impact: a reader may again treat a null model as the only sign of a failed read, which is the mistake behind RR-machine-read-01. Fix: say that the model is null only for SM022 placement failures, and that a stopped read still returns a model with empty lists plus its error diagnostics, so callers must check the diagnostics. Recurrence: the new StoppedChildRead test pins the behaviour.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:119

Opportunity. The new SM032 has no entry in this file's Design catalogue, although the other diagnostics are described there with the reason for their severity. RR-machine-read-09 was an evidence gap about exactly this rule and said it would live beside SM024. Trigger (produced): looking up why SM032 exists or why it is a Warning. Impact: the catalogue is incomplete for the one id this change adds. Fix: add an SM032 Warning entry after SM024. It should say that a violation row (.OnViolation() or .On<InvariantViolated>()) on a state where neither it nor any state inside it declares an invariant can never fire, and that it is a Warning like SM024 because the machine still runs. Recurrence: none proposed for prose.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:394

Opportunity. The nested-invariant half of ViolationWithoutAnInvariantInTheSubtree_Should_WarnAndEmit can pass without testing anything. It asserts only that SM032 is absent and that there are no compiler errors. ReportUnraisedViolations returns early when the interpreter has any error, and a machine that is not emitted still compiles. Trigger (produced): a later edit to the shared Clean chain or to a rule makes this chain report a generator error. Impact: the test stays green while the descendant check is no longer exercised. I read the current chain as valid, so the test is meaningful today. Fix: also assert nestedRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem(), as the first half of the test does. Recurrence: that assertion.

## Reviewer summary

I reviewed task 074 at 0182a857 against the card, the task 057 findings it came from, and the implementer's restated goal. The restatement matches the task, so there is no misread to record.

All seven findings are fixed in code, and I found no behaviour bugs. Four small findings are open. Three are Design comments that the change left wrong or incomplete. One is a test assertion that would still pass if its test chain broke. None changes product behaviour, but every open finding needs a fix pass.

I ran no build, tests or audit, and no targeted command. The recorded results show the build passing with 0 errors, the four edited test classes passing (15, 18, 19 and 26 tests), and the audit passing with 0 failures. The rest of the test suite was not run locally and is left to CI.

One thing to know: a containing machine now hides its own entry point, exit point and context errors while its submachine has any error. The card asks for this. Those errors appear once the submachine is fixed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
