# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ce2f7982ad418b73e7b6b0d1c1cd5bf16d43394..48582a4f0f4fdfe634cfb718bd30e3c60eb0f400
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-ramani-classes-tests/snapshots/ledger-model.verified.svg:1

Violation. The refreshed ledger snapshot accepted a visible rendering regression that the recorded Results did not mention: with TimeWarp.Pele 1.0.0-beta.10 the labels 'Accounts 1..*' (755.59, 463.55) and 'Account 1' (764.98, 457.55) print over each other and over the AssetAccount generalization edge. Trigger (produced): render the repo's own ledger class model. Impact: both labels are unreadable in that diagram. Fix requested in round 1: file the defect in timewarp-pele and state it in Results, without hand-editing the SVG. Fixed: timewarp-pele task 089 is on that repo's master (cac72b2) with the ledger reproduction, the label coordinates and a ClassLayoutSpec checklist item for labels of different edges on one node side. Results now describe the overlap and link the task. The overlap itself remains in beta.39 until Pele fixes it. Recurrence: the ClassLayoutSpec assertion requested in Pele task 089.

### M2 — Severity: nit — Status: fixed

- Location: tools/dev-cli/Directory.Build.props:5

Opportunity. A comment cited an RCS1194 rule in the root .editorconfig that this change removed, and the RCS1046 and RCS1194 NoWarn entries suppressed nothing because no Roslynator package is referenced. Fixed: ddd6090 removes the RCS1194 sentences and both ids, and the matching two entries are gone from .tools/timewarp/ganda/audit/suppression-baseline.json. The other NoWarn ids are unchanged. Recurrence: an audit check that flags NoWarn ids whose analyzer is not referenced (proposed, not existing).

### M3 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/endpoints/workflow-command.release-publish.cs:40

Violation, constructed. A missing gh binary is reported as GhFailed ('gh run list failed') instead of GhUnavailable, which tells the operator to install gh. Trigger (constructed): run the release pipeline on a machine without gh; no org machine or runner is known to lack it. Impact: a less helpful message; the pipeline still aborts before any push. Fix: return GhUnavailable when ghRunListResult.Output.NotFound is true. Recurrence: use the shared ReleasePipeline instead of a local copy. Wontfix rationale: constructed trigger, recorded once; does not block. The fix pass did not touch this file.

## Reviewer notes

Reviewed the delta since round 1, 0ce2f79 to 48582a4. Outside the kitchen it touches two files: tools/dev-cli/Directory.Build.props and the audit suppression baseline.

M1: I read the linked timewarp-pele task 089 on GitHub. The linked commit is that repo's current master. The task names the ledger model, the edges that share a side of Account, and the label coordinates, which match the committed SVG. Its checklist asks for a non-overlap assertion across different edges. Results now state the overlap and link the task. The SVG was not hand-edited.

M2: The NoWarn edit removes only RCS1046 and RCS1194, and the baseline drops the same two entries. A search of tracked files found no Roslynator package reference, and none of the 26 project.assets.json files in the worktree names one, so the removal cannot expose new diagnostics.

M3: The release-publish file is unchanged, so the wontfix stands.

Recorded gates: Results cover the fix delta with a dev CLI self-install, a build, the ledger snapshot test and an audit run. The branch is behind local master only by kanban commits for this task.

Outside the change: tests/Directory.Build.props still lists RCS1046, RCS1102 and RCS1110, which appear equally unused. This task did not edit that file, so it is noted here and not raised as a finding.

The restatement still matches the task, so there is no misread to record.

Conclusion: no open findings.
