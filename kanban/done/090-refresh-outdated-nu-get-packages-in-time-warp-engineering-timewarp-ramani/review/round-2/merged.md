# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ce2f7982ad418b73e7b6b0d1c1cd5bf16d43394..48582a4f0f4fdfe634cfb718bd30e3c60eb0f400
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-classes-tests/snapshots/ledger-model.verified.svg:1

Violation. The refreshed ledger snapshot accepted a visible rendering regression that the recorded Results did not mention: with TimeWarp.Pele 1.0.0-beta.10 the labels 'Accounts 1..*' (755.59, 463.55) and 'Account 1' (764.98, 457.55) print over each other and over the AssetAccount generalization edge. Trigger (produced): render the repo's own ledger class model. Impact: both labels are unreadable in that diagram. Fix requested in round 1: file the defect in timewarp-pele and state it in Results, without hand-editing the SVG. Fixed: timewarp-pele task 089 is on that repo's master (cac72b2) with the ledger reproduction, the label coordinates and a ClassLayoutSpec checklist item for labels of different edges on one node side. Results now describe the overlap and link the task. The overlap itself remains in beta.39 until Pele fixes it. Recurrence: the ClassLayoutSpec assertion requested in Pele task 089.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/Directory.Build.props:5

Opportunity. A comment cited an RCS1194 rule in the root .editorconfig that this change removed, and the RCS1046 and RCS1194 NoWarn entries suppressed nothing because no Roslynator package is referenced. Fixed: ddd6090 removes the RCS1194 sentences and both ids, and the matching two entries are gone from .tools/timewarp/ganda/audit/suppression-baseline.json. The other NoWarn ids are unchanged. Recurrence: an audit check that flags NoWarn ids whose analyzer is not referenced (proposed, not existing).

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.release-publish.cs:40

Violation, constructed. A missing gh binary is reported as GhFailed ('gh run list failed') instead of GhUnavailable, which tells the operator to install gh. Trigger (constructed): run the release pipeline on a machine without gh; no org machine or runner is known to lack it. Impact: a less helpful message; the pipeline still aborts before any push. Fix: return GhUnavailable when ghRunListResult.Output.NotFound is true. Recurrence: use the shared ReleasePipeline instead of a local copy. Wontfix rationale: constructed trigger, recorded once; does not block. The fix pass did not touch this file.

## Reviewer summary

Round 2 passes with no open findings. M1 and M2 are fixed, M3 stays wontfix, and the fix pass introduced nothing new. The disposition is accepted-exceptions because of M3.

M1 (bug, fixed): the ledger diagram still draws "Accounts 1..*" and "Account 1" on top of each other, and beta.39 will ship that way. Round 1 asked for the defect to be filed and disclosed, not hand-edited, and that is done. Timewarp-pele task 089 is on that repo's master with the ledger model as the reproduction, and Results now describe the overlap and link the task.

M2 (nit, fixed): the false comment and the unused RCS1046 and RCS1194 suppressions are gone from the dev CLI, and the audit baseline matches.

M3 (nit, wontfix): a missing gh binary is still reported as a failed run list. No org machine or runner is known to lack gh.

I ran no build, test, audit or hook. The implementer recorded a successful dev CLI self-install, a passing build, the ledger snapshot test passing, and an audit with 50 passes, 0 failures and 3 warnings. I added the round 2 result and disposition to work.md.

Risks and follow-ups:
- The release pipeline has not been run, so the wave release will be the first live use of the migrated steps.
- I did not check CI for this branch.
- tests/Directory.Build.props still lists RCS1046, RCS1102 and RCS1110, which look just as unused. This task did not touch that file, so I raised no finding.
