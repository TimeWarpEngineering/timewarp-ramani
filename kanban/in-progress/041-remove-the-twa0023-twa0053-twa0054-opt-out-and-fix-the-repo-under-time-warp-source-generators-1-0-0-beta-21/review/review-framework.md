# Review framework

## Budget (by-diff)

- Lines changed: 162
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Round 1 scope

**Date:** 2026-12-09
**Host task:** kanban/in-progress/041-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix-the-repo-under-time-warp-source-generators-1-0-0-beta-21/
**Diff scope:** branch `task/041-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix` vs `master` (merge base; commits 3263f50, 545bbae, f774f85), 475 files
**Plan / brief:** remove the TWA0023/TWA0053/TWA0054 opt-out from `.editorconfig` and the suppression baseline, and fix the code (comments into Purpose/Design regions, dated text out, identifiers renamed to their type stem), without suppressions
**Effort:** 3, roster axis general (one general reviewer, run by the review oracle)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), this ganda task-work review node

## Round 2 scope

**Date:** 2026-12-09
**Diff scope:** the round-1 fix delta, commits 5615e6d (comment text, 70 files) and 72c212d
(kanban land), plus the updated `## Results` / `### Gates`
**Effort:** 2 (by-diff budget above), roster axis general (one general reviewer, run by the review
oracle)
**Session IDs:** review oracle round 2 (claude, claude-opus-5-5), this ganda task-work review node

## Round 3 scope

**Date:** 2026-12-09
**Diff scope:** the round-2 fix delta, commits 6d8e7ea (comment text in 6 `.cs` files plus kitchen)
and 2bad883 (kanban land), plus the updated `## Results` / `### Gates`
**Effort:** 1 (by-diff budget above), roster axis general (one general reviewer, run by the review
oracle)
**Session IDs:** review oracle round 3 (claude, claude-opus-5-5), this ganda task-work review node

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
