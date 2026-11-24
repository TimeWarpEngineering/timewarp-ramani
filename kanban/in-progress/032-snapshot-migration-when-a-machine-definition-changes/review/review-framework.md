# Review framework — task 032

**Date:** 2026-11-24
**Host task:** kanban/in-progress/032-snapshot-migration-when-a-machine-definition-changes/
**Diff scope:** branch `task/032-snapshot-migration-when-a-machine-definition` vs merge-base `master` (`ef930950`). Three commits, 377 lines: research recorded in `task.md`, task moved to in-progress, `<Version>` set to `1.0.0-beta.25` in `source/Directory.Build.props`.
**Plan / brief:** Research only. Document `Restore` on a definition-hash mismatch, check whether ganda has hit that mismatch, sketch a versioned migrate hook, and bump the package version. No migrate-hook implementation.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review grok 01a20dd0-4de4-7f83-bc5c-e0e1fd764fa0 (2026-11-24). Implementer session 6e6cfaa0-a1fa-4dbe-b533-e940ee0938ff.

## Budget (by-diff)

- Lines changed: 377
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
