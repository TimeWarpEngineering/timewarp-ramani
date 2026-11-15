# Review framework — task 027

**Date:** 2026-11-16
**Host task:** kanban/in-progress/027-trace-coverage-report-and-givenwhenexpect-helper/
**Diff scope:** branch `task/027-trace-coverage-report-and-givenwhenexpect-helper` vs merge-base with `master` (product commit `e313ed5`; about 1850 insertions). Review is of that diff and `## Results` / `### How to validate`. Gates were not re-run.
**Plan / brief:** Trace coverage report over declared transitions and refusals, run on the example trace files, given/when/expect helper only where it shortens those files, and one verification-limits sentence.
**Effort:** 3 (by-diff, 1878 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** grok review oracle `01a1e0e6-2621-7ce1-b7dd-3cf0fd62f473` (2026-11-16). Implementer session was not reported (see `## Session`).

## Budget (by-diff)

- Lines changed: 1878
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
