# Review framework

## Budget (by-diff)

- Lines changed: 41817
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Framework — task 002

**Date:** 2026-11-06
**Host task:** kanban/in-progress/002-move-ramani-bsm-from-taratibu-repo-to-this-repo/
**Diff scope:** branch `task/002-move-ramani-bsm-from-taratibu-repo-to-this-repo` (HEAD `829d1d1`) vs merge-base with `master` `bc162a9`. 222 files, +41814 / -3.
**Plan / brief:** move the Ramani state machine runtime, generator, Pele adapter, Blazor component, tests, the Mermaid parse harness, and the AOT sample from timewarp-taratibu commit `2556e87d` into this repo; leave the journal adapter in taratibu; keep package ids and namespaces.
**Effort:** 3 (by-diff budget); roster axis general only
**Reviewer roster:** general
**Session IDs:** review oracle (claude-opus-5-5, Claude Code headless print mode; session id not exposed to the oracle)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
