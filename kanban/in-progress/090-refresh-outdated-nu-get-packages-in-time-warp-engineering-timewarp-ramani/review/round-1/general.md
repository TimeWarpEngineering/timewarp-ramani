# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 26c78460e4b82b67b2aba151248b5f3bbf7d7720..0ce2f7982ad418b73e7b6b0d1c1cd5bf16d43394
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-ramani-classes-tests/snapshots/ledger-model.verified.svg:1

Violation. The refreshed ledger snapshot accepts a visible rendering regression that the recorded Results do not mention. Trigger (produced): render the repo's own ledger class model with TimeWarp.Pele 1.0.0-beta.10. The cardinality label 'Accounts 1..*' is centred at (755.59, 463.55) and 'Account 1' at (764.98, 457.55), 6 units apart vertically at font size 13, so they print over each other and over the AssetAccount generalization edge. On origin/master the same labels were at y 1114.55 and y 1022.55 and did not touch. Impact: both labels are unreadable in the ledger diagram, Ramani beta.39 ships that rendering, and the snapshot test now pins it as expected output. Pele task 088, released in beta.10, was meant to prevent end-label overlaps, so this is a case it missed. work.md says only that the snapshots were refreshed for the new layout with unchanged labels, which hides the regression. Fix: do not hand-edit the SVG. File a timewarp-pele kanban task for the overlap, giving the ledger model as the reproduction (two associations and two generalizations ending on the same side of Account). Then state the known overlap and that task id in Results. Keep the bump unless Steven prefers to wait for a fixed Pele. Recurrence: extend Pele's ClassLayoutSpec non-overlap assertion to labels of different edges that end on the same node side.

### M2 — Severity: nit — Status: open

- Location: tools/dev-cli/Directory.Build.props:6

Opportunity. The comment says 'RCS1194 is none in the root .editorconfig', but this change removes every RCS rule from .editorconfig, so the comment is now false. Trigger (produced): read the comment after this diff. No tracked project file references a Roslynator package, and no project.assets.json in the worktree names one, so the RCS1046 and RCS1194 entries in that NoWarn list suppress nothing. Impact: a stale reason and dead suppressions. Fix: delete the RCS1194 sentences from the comment and drop RCS1046 and RCS1194 from this NoWarn, then let the audit refresh the matching entries in suppression-baseline.json. Recurrence: an audit check that flags NoWarn ids whose analyzer is not referenced (proposed, not existing).

### M3 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/endpoints/workflow-command.release-publish.cs:40

Violation, constructed. A missing gh binary is reported as GhFailed ('gh run list failed') instead of GhUnavailable, which tells the operator to install gh. Trigger (constructed): run the release pipeline on a machine without gh; no org machine or runner is known to lack it. Amuru reports a missing binary through CommandOutput.NotFound, and the shared ReleasePipeline in Nuru.DevCli beta.33 checks ghRunListResult.Output.NotFound before Success, while this migrated copy does not. Amuru beta.19 already had NotFound, so the gap predates this change. Impact: a less helpful message; the pipeline still aborts before any push. Fix: return GhUnavailable when ghRunListResult.Output.NotFound is true. Recurrence: use the shared ReleasePipeline instead of a local copy. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full product diff from origin/master to 0ce2f79 against the task, the implementer restatement and the recorded Results.

Versions: TimeWarp.Pele goes from beta.9 to beta.10 and Ramani from beta.38 to beta.39, as the task asks. The Nuru, Amuru and Jaribu bumps and the .editorconfig and BannedSymbols.txt edits are recorded as audit changes, which org policy treats as the intended baseline.

Release tooling: I compared Nuru.DevCli beta.31 with beta.33 and decompiled Amuru.Tools beta.20. CiRunLookup.ListRunsAsync keeps the same workflow, commit and success filters, and Candidates still orders through CiRunPromotion. The check-version handler prints the specific cause and sets exit code 1 on every rejected outcome, so RunStepAsync still aborts the release. The generic abort line loses detail but the cause is printed just above it. The only gap found is the missing-gh message (M3).

Snapshots: a script comparison showed the same element, class, text and edge-id counts in both SVGs before and after. I rendered the new files with rsvg-convert. The roster diagram is clean. The ledger diagram has two role labels drawn over each other, which the coordinates in the file confirm (M1).

Recorded gates: Results cover the build, 52 filtered tests, check-version and the audit, and they say plainly that the release pipeline was not run. They omit the label overlap.

Leftover references: removing the Roslynator rules from .editorconfig left one comment that is now false (M2).

Conclusion: the code changes are correct; M1 and M2 need a fix pass.
