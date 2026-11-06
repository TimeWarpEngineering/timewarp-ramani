# Review framework

## Budget (by-diff)

- Lines changed: 2307
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

# Review framework — task 009

**Date:** 2026-11-06
**Host task:** kanban/in-progress/009-move-the-ramani-journal-adapter-timewarpramanitaratibu-here-and-consume-timewarptaratibu-as-a-package/
**Diff scope:** branch `task/009-move-the-ramani-journal-adapter-timewarpramanitara` (HEAD `11dd665`) vs `master` (merge base; master is ahead only by kanban land commits)
**Plan / brief:** copy `source/timewarp-ramani-taratibu` and `tests/timewarp-ramani-taratibu-tests` from timewarp-taratibu master `794f6d9`; consume `TimeWarp.Taratibu` 1.0.0-beta.18 as a package from `github-timewarp`
**Effort:** 3 (by-diff budget); roster axes: general
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), ganda task work headless, 2026-11-06

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
