# Review framework

## Budget (by-diff)

- Lines changed: 158
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

# Review framework — task 017

**Date:** 2026-11-08
**Host task:** kanban/in-progress/017-theme-pele-diagram-variables-in-the-blazor-demo-so-edges-are-visible-in-dark-mode/
**Diff scope:** branch `task/017-theme-pele-diagram-variables-in-the-blazor-demo-so` vs `master` (product change: `samples/ramani-blazor-demo/wwwroot/css/tokens.css`, +22 lines; rest is kanban kitchen)
**Plan / brief:** map the `--pele-*` diagram color variables onto the demo `--demo-*` tokens in `:root` and under `prefers-color-scheme: dark`, so edges show in dark mode
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle claude-opus-5-5 (ganda task work, print mode)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
