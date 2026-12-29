# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 26c78460e4b82b67b2aba151248b5f3bbf7d7720..0ce2f7982ad418b73e7b6b0d1c1cd5bf16d43394
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-ramani-classes-tests/snapshots/ledger-model.verified.svg:1

Violation. The refreshed ledger snapshot accepts a visible rendering regression that the recorded Results do not mention. Trigger (produced): render the repo's own ledger class model with TimeWarp.Pele 1.0.0-beta.10. The cardinality label 'Accounts 1..*' is centred at (755.59, 463.55) and 'Account 1' at (764.98, 457.55), 6 units apart vertically at font size 13, so they print over each other and over the AssetAccount generalization edge. On origin/master the same labels were at y 1114.55 and y 1022.55 and did not touch. Impact: both labels are unreadable in the ledger diagram, Ramani beta.39 ships that rendering, and the snapshot test now pins it as expected output. Pele task 088, released in beta.10, was meant to prevent end-label overlaps, so this is a case it missed. work.md says only that the snapshots were refreshed for the new layout with unchanged labels, which hides the regression. Fix: do not hand-edit the SVG. File a timewarp-pele kanban task for the overlap, giving the ledger model as the reproduction (two associations and two generalizations ending on the same side of Account). Then state the known overlap and that task id in Results. Keep the bump unless Steven prefers to wait for a fixed Pele. Recurrence: extend Pele's ClassLayoutSpec non-overlap assertion to labels of different edges that end on the same node side.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tools/dev-cli/Directory.Build.props:6

Opportunity. The comment says 'RCS1194 is none in the root .editorconfig', but this change removes every RCS rule from .editorconfig, so the comment is now false. Trigger (produced): read the comment after this diff. No tracked project file references a Roslynator package, and no project.assets.json in the worktree names one, so the RCS1046 and RCS1194 entries in that NoWarn list suppress nothing. Impact: a stale reason and dead suppressions. Fix: delete the RCS1194 sentences from the comment and drop RCS1046 and RCS1194 from this NoWarn, then let the audit refresh the matching entries in suppression-baseline.json. Recurrence: an audit check that flags NoWarn ids whose analyzer is not referenced (proposed, not existing).

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.release-publish.cs:40

Violation, constructed. A missing gh binary is reported as GhFailed ('gh run list failed') instead of GhUnavailable, which tells the operator to install gh. Trigger (constructed): run the release pipeline on a machine without gh; no org machine or runner is known to lack it. Amuru reports a missing binary through CommandOutput.NotFound, and the shared ReleasePipeline in Nuru.DevCli beta.33 checks ghRunListResult.Output.NotFound before Success, while this migrated copy does not. Amuru beta.19 already had NotFound, so the gap predates this change. Impact: a less helpful message; the pipeline still aborts before any push. Fix: return GhUnavailable when ghRunListResult.Output.NotFound is true. Recurrence: use the shared ReleasePipeline instead of a local copy. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 needs a fix pass: one bug and one nit are open.

The Pele beta.10 bump, the beta.39 version and the release tooling migration to Nuru.DevCli beta.33 all read correct. The implementer's restatement matches the task, so no misread was recorded.

M1 (bug): the refreshed ledger class diagram snapshot now draws two role labels, "Accounts 1..*" and "Account 1", on top of each other beside the Account class. The previous snapshot had them 92 units apart. Preventing this kind of overlap was the purpose of Pele task 088, which shipped in beta.10, so this is a remaining Pele defect. The recorded Results describe the snapshots as a clean layout refresh and do not mention it. The fix here is to file it in timewarp-pele and record it in Results, not to hand-edit the snapshot.

M2 (nit): a comment in tools/dev-cli/Directory.Build.props cites an .editorconfig rule that this change deleted.

M3 (nit, wontfix): if the gh binary is missing, the release step reports a failed run list instead of a missing CLI. No org machine or runner is known to lack gh.

I ran no build, test, audit or hook. I read the package sources and decompiled Amuru to check the API migration. I also compared the old and new SVGs by script and rendered the new ones to look at them. The implementer recorded a passing build, 52 passing filtered tests and a passing audit. The release pipeline itself has not been run, so the wave release will be the first live use of the migrated steps. No CI run was listed for this branch yet.

## Reviewer detail

fix pass needed for open findings M1, M2
