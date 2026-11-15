# Review framework — task 027

**Date:** 2026-11-16
**Host task:** kanban/in-progress/027-trace-coverage-report-and-givenwhenexpect-helper/
**Diff scope:** Round 1 reviewed the branch vs merge-base with `master` (product commit `e313ed5`). Round 2 reviews only the delta since round-1 `base.sha` `6fd0717` (`b383ba7` plus the kanban land), about 334 lines, and the updated `## Results` / `### How to validate`. Gates were not re-run.
**Plan / brief:** Trace coverage report over declared transitions and refusals, run on the example trace files, given/when/expect helper only where it shortens those files, and one verification-limits sentence. Round 2 checks the M1 and M2 fix.
**Effort:** Round 1 was 3 (1878 lines). Round 2 is 2 (334 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** Round 1 grok review oracle `01a1e0e6-2621-7ce1-b7dd-3cf0fd62f473` (2026-11-16). Round 2 grok review oracle `01a1e0f9-aa30-7511-aba8-79b009315c9e` (2026-11-16). Implementer session was not reported (see `## Session`).

## Budget (by-diff)

- Lines changed: 334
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
