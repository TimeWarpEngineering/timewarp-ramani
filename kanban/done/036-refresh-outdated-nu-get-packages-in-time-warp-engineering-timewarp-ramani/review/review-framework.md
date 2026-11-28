# Review framework — task 036

**Date:** 2026-11-26
**Host task:** kanban/in-progress/036-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-ramani/
**Diff scope:** branch `task/036-refresh-outdated-nu-get-packages-in-time-warp` vs merge-base `919e6f767752574d6cdc96c24c35ad62f2391006` (`master`). Product diff: `Directory.Packages.props` (`TimeWarp.Pele` pin) and `source/Directory.Build.props` (`<Version>`). Kitchen: `task.md`. This review's files are uncommitted under `review/`.
**Plan / brief:** `## Goal (implementer restatement)` in `task.md` — pin `TimeWarp.Pele` `1.0.0-beta.3` and set `<Version>` to `1.0.0-beta.26`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a215ce-eddd-77b0-ba95-072053e70246`; implementer session `d063caeb-33e5-4977-a9ac-b76f1767be7b` (recorded on `task.md`)

## Budget (by-diff)

- Lines changed: 54
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
