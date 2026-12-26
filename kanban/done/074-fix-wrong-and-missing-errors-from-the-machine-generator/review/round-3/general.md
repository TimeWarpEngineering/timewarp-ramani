# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a9eec5c0f53d1b699d579827a450367935160ecd..2e089ab941c6967034ed5dfabb54ca76635977f8
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani/state-builder.submachine.cs:75

Opportunity (documentation drift). The Scope (SM025) paragraph did not say that history of either kind inside a machine used as a submachine is SM025. Fixed in round 2: it now says so, gives the reason, and limits the allowed shallow history to the containing machine's history over a submachine state. The merge did not change this text.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region said the model is null after a read failure. Fixed in round 2: it now says the model is null only for a placement failure (SM022) or when TState is not a concrete enum (SM012), and that a stopped read still returns a model whose diagnostics callers must check. The merge did not change this text.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:122

Opportunity. SM032 had no entry in the Design catalogue. Fixed in round 2: an SM032 Warning entry follows SM024 and explains the rule and its severity. The merge did not change this text.

### M4 — Severity: nit — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:395

Opportunity. The nested invariant case could pass without generating anything. Fixed in round 2: it asserts that exactly one source is generated. The assertion is still there after the merge, and the recorded run of this class after the merge passed 19 of 19.

## Reviewer notes

I reviewed the delta from 0cda5720 to 2e089ab9: the merge commit 882baf03, its conflict resolution, and the kanban record commits.

Conflict resolution: Done() in TransitionBuilder now tests whether the draft's target is an ExitPoint, where it used to test the removed ExitPointName field. SetTarget is the only place a target is set, so the two checks are equivalent. The check still runs after the missing-target check and before the check on internal, local and branch targets, which is master's version unchanged. The phase 4 builder test covers both the violation and the fault case.

Rest of the merge: transition-builder.cs is the only source or test file both sides changed. The task's other source and test changes are the same before and after the merge. Master's emitter changes concern the SendAsync waiter and do not depend on the violation, history or submachine diagnostics this task changed. No runtime code still uses the removed target fields.

Record: Results covers the build, six relevant test classes and the audit after the merge. The generator snapshot tests are not in that list and are left to CI, which was still running.

Conclusion: M1 to M4 remain fixed, there are no new findings, and the disposition is clean.
