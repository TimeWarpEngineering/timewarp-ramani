# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a9eec5c0f53d1b699d579827a450367935160ecd..2e089ab941c6967034ed5dfabb54ca76635977f8
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/state-builder.submachine.cs:75

Opportunity (documentation drift). The Scope (SM025) paragraph did not say that history of either kind inside a machine used as a submachine is SM025. Fixed in round 2: it now says so, gives the reason, and limits the allowed shallow history to the containing machine's history over a submachine state. The merge did not change this text.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region said the model is null after a read failure. Fixed in round 2: it now says the model is null only for a placement failure (SM022) or when TState is not a concrete enum (SM012), and that a stopped read still returns a model whose diagnostics callers must check. The merge did not change this text.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:122

Opportunity. SM032 had no entry in the Design catalogue. Fixed in round 2: an SM032 Warning entry follows SM024 and explains the rule and its severity. The merge did not change this text.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:395

Opportunity. The nested invariant case could pass without generating anything. Fixed in round 2: it asserts that exactly one source is generated. The assertion is still there after the merge, and the recorded run of this class after the merge passed 19 of 19.

## Reviewer summary

Round 3 reviewed what changed since round 2: the merge of origin/master (a9eec5c, which brings in task 076's transition refactor) and its conflict resolution. I found nothing new. M1 to M4 stay fixed and the review is clean.

The merge had one code conflict, in source/timewarp-ramani/transition-builder.cs. Task 076 replaced the builder's separate target fields with a shared draft, so the check that refuses .ExitVia(name) on violation and fault rows had to be rewritten against it. The rewritten check does the same thing as before. A comparison of the task's source and test changes before and after the merge shows that line as the only difference.

I ran no build, tests or audit, and no targeted command. The implementer recorded the build passing with 0 errors, six test classes passing (15, 19, 10, 5, 15 and 19 tests), and the audit passing with 0 failures. The generator snapshot tests, whose expected files came in from master, have no recorded local run after the merge, so CI has to cover them.

CI on PR #58 (https://github.com/TimeWarpEngineering/timewarp-ramani/pull/58) was still running when I last checked, on the merge commit 882baf03. The commit after it changes only work.md. GitHub reports the PR as mergeable. The local copy of origin/master is two commits ahead of the branch, both kanban-only.

The implementer's restated goal still matches the card, so there is no misread to record. I updated the review disposition in work.md and left it unstaged for the host.
