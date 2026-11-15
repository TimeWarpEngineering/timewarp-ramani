# Review framework — task 028

**Date:** 2026-11-16
**Host task:** kanban/in-progress/028-adopt-time-warp-builder-2-x-and-time-warp-source-generators-beta-16/
**Diff scope:** branch `task/028-adopt-time-warp-builder-2-x-and-time-warp-source` vs `master` (product commits `f1fe4cb` and `8c68366`). 108 lines changed on the branch, as recorded below.
**Plan / brief:** Adopt `TimeWarp.Builder` 2.1.0-beta.1 by dropping `net10.0` from the Ramani libraries and the AOT host, move `Microsoft.CodeAnalysis.CSharp` to 5.12.0 where that is safe, keep `TimeWarp.SourceGenerators` at 1.0.0-beta.16, remove the `package-pin-currency` hold, and target both generator projects at `net11.0`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** round 1 review oracle grok session `01a1e0c0-e221-7bd0-a055-967e9ffb7f83` (2026-11-16). Round 2 review oracle grok session `01a1e0c8-5abb-7151-af77-40a767851ca3` (2026-11-16). Implementer session was not reported.

## Round 2

Re-review after the generator TFM pass. Prior round stays immutable under `review/round-1/`. Same effort and roster. Gates were not re-run.

## Budget (by-diff)

- Lines changed: 108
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
