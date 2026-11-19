# Review framework — task 033

**Date:** 2026-11-19
**Host task:** kanban/in-progress/033-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-ramani/
**Diff scope:** branch `task/033-refresh-outdated-nu-get-packages-in-time-warp` vs merge-base `a1361f7` (`origin/master`). Product diff: `Directory.Packages.props` and five `tools/dev-cli` files (146 lines in the budget count; `git diff --stat` vs the merge-base is 106 insertions and 40 deletions, including `task.md`).
**Plan / brief:** Bump the seven dev-only TimeWarp pins listed in the task. Leave `<Version>` in `source/Directory.Build.props` unchanged. The implementer also moved dev-CLI `Shell.Builder("dotnet"|"gh")` call sites onto Amuru.Tools builders after AMURU0001.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review round 1 grok `01a1f1af-6b18-7dc3-a8e5-35981a2a762a` (2026-11-19). Review round 2 grok `01a1f1b9-12db-7ef1-b0f1-278d2e281c69` (2026-11-19). Implementer session was not reported.

## Budget (by-diff)

- Round 1 lines changed: 146 (branch vs merge-base, including `task.md`)
- Round 2 lines changed: 98 (kitchen delta `095b6c7..0cd8bee`; product diff empty)
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Round 2

**Date:** 2026-11-19
**Diff scope:** `095b6c768c2c6ea7c7b1dc64fbb0d9066b6c4c68` (`review/round-1/base.sha`) through `0cd8beedc6321aa4c9410c975d5f0eb9bf698ba0`. No product files. Kitchen only: the Jaribu suite record in `task.md`, and the landed round-1 review files.
**Effort:** 1 (general only)
**Session ID:** grok `01a1f1b9-12db-7ef1-b0f1-278d2e281c69`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
