# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1ca47b918c0dcc4c3ab93f034f3640b986ec0104..0ad00600da1875ab8a3a23b550dae484c860256e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani/trace-coverage.cs:136

Violation. Transitions that target an exit point still count, and no trace can close them, so RR-machine-dsl-05 is only partly fixed. Trigger (produced): TaskWorkMachine has five .ExitVia rows (tests/timewarp-ramani-tests/examples/stacked-task-set-machine.cs:227-254) and InnerLogMachine has three. Started on its own, such a row calls ThrowIfNotSubmachine and throws, so the step is never reported. Inside a host, DispatchAsSubmachine never calls BeginTransitions or NotifyStep, and MachineStep's Design says a child's rows are not in the host's step. Impact: IsComplete can never be true for a machine with an exit point, which is the defect the card names. The new test EntryPoints_Should_NotCountAsStandaloneDecisions pins it by expecting 7 declared transitions, three of which are exit rows (trace-coverage.cs:157). Fix: in Index, give these rows their ordinal as now, so later rows of the same state keep matching the generator, but leave a transition whose target is an ExitPoint pseudostate out of Items. Update the Design region and the guide to state the same rule for entry and exit points, and expect 4 in the test. Recurrence: a full standalone trace of InnerLogMachine that expects no unexercised transitions.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-ramani-tests/coverage/trace-coverage.cs:137

Opportunity. Paths this change adds or fixes have no coverage test, though the Results say history defaults are credited exactly. (1) No coverage test fires a history default row: the only one in the example reports, Reviewing.H* --> Classify, is pinned as not exercised. A mismatch between the emitted identity and the Rows key would throw KeyNotFoundException from OnStep, inside the machine's step. (2) A doActivity that ends with nothing to complete (CompositeDoMachine when its activity ends before BoxEnd) is a named case of RR-machine-dsl-05 with no test that the step is not listed as unmatched. (3) A refusal by an active child (RsInnerMachine in its host) is the other named case, and nothing tests the new Submachines is null check in Record. Reading the code, all three look right. Fix: add one small test for each with the existing conformance machines. Recurrence: those tests.

### M3 — Severity: nit — Status: open

- Location: documentation/trace-coverage.md:37

Opportunity (documentation drift). Some text still describes the deleted search. The guide's table says of UnexercisedTransitions 'No observed step can have taken it' (line 37); the report now knows, so it should say no observed step took it. Line 39 says UnmatchedSteps holds 'a step no declared transition explains', but Record now lists only ignored signals and refusals that no declared refusal covers. readme.md line 6 repeats that idea with 'which observed steps no declaration explains'. In source/timewarp-ramani/machine-step.cs:14, 'Both default to one shared empty array' now has three members to describe, and an observed step with fired rows holds its own array, so two such steps do not compare equal by value. Trigger (produced): anyone reading the guide or the Design region. Fix: reword these four places. Recurrence: none proposed for prose.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-ramani/trace-coverage.credit.cs:77

Opportunity (deletion). AddStep still takes a List<TraceCoverageStep> steps parameter from when there were two lists, unmatched and ambiguous. Both remaining callers (trace-coverage.cs:86 and trace-coverage.credit.cs:74) pass Unmatched. Trigger (produced): the ambiguous list was deleted in this change. Impact: a parameter that suggests a choice that no longer exists. Fix: drop the parameter and use Unmatched directly, for example as AddUnmatched. Recurrence: none needed.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani/trace-coverage.cs:88

Violation, constructed. A refusal declared on a submachine state can never be credited, because Record skips every refusal while a submachine is active. Trigger (constructed): a host that declares .Refuse or .RefuseOthers on its submachine state. The builder allows it, but no machine found in this repository declares one, and review 057 says no org product uses submachines. Impact: that refusal stays 'not exercised' in every report. The card allowed credit when the reason identifies the refusal, and the change leaves that out. Fix if it is ever needed: have the generated step say whether the child or the host refused. Recurrence: a coverage test with a refusing host. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full diff against the restatement, the task and the original findings in review 057, plus the emitters and builder code it reaches.

Correctness: the source name and ordinal match on both sides. The interpreter and the builder both add a state's rows in declaration order, exit bindings included, and the collector maps an exit binding back to its owner state. Every place a row fires records it: inline dispatch, Fire methods with Else and junction targets, orthogonal FireRow and FireRowOnEntry, choice selection, history defaults and region initials. Orthogonal machines cannot also have history, choice, junction, activities or submachines (the validator refuses them), so those emitters need no extra recording. BeginTransitions runs at each step start, so rows from an aborted step cannot leak into the next one. The deferral check ignores the junction branch it reads and records nothing.

Card items: findings 01 to 04 go away with the search. Finding 06 is done. For finding 10, four of the five places already read correctly and the fifth was in a deleted file. Finding 05 is only partly fixed: exit point rows remain as gaps no trace can close (M1).

The pinned example reports changed for the stated reason, exact rows in place of guesses, so no check was weakened there. Tests miss three paths the change relies on (M2). Some wording still describes the search (M3), and one parameter is left over (M4). The host-refusal case is constructed and recorded as wontfix (M5).

The recorded results cover the build, the changed test classes and the audit, in the same form as earlier tasks in this repo. I ran no gates and no targeted test.
