# Review framework — task 034

**Date:** 2026-11-23
**Host task:** kanban/in-progress/034-ancestor-aware-signal-introspection-and-dynamic-refuse-t-reason-factory/
**Diff scope:** branch `task/034-ancestor-aware-signal-introspection-and-dynamic` vs `master` (4 commits, 1329 lines changed). Product diff is `b3e3452` plus the dev-CLI pin bump `3f792a9` and the kanban land commit. Untracked kitchen files under `review/` are this round.
**Plan / brief:** Ancestor-aware `SignalsEffectiveIn(TState)` and `.Refuse<TSignal>(Func<TContext, string>)` on TimeWarp.Ramani, with docs and tests. Goal restatement in `task.md`.
**Effort:** 3 (by-diff). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** grok 01a208f0-244b-76c3-b06a-3adcb272167e

## Budget (by-diff)

- Lines changed: 1329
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
