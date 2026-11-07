# Review framework — task 012

**Date:** 2026-11-07
**Host task:** kanban/in-progress/012-machine-wide-refuseothers-default/
**Diff scope:** branch `task/012-machine-wide-refuseothers-default` vs merge-base `bd1c8d63` (master). Product commit `aab027c`. 38 files, +990/−76.
**Plan / brief:** Machine-wide `.RefuseOthers(reasonFactory)` on the machine builder. It is consulted last, after the active chain and any state-level `RefuseOthers`. The factory is `Func<TContext, TState, ISignal, string>`. A second call throws at Build and is SM023. SM027/SM028 stay quiet. SM029 is reported once on an exhaustive machine and says the proof is the machine-wide fallback. SM031 warns when `OnUnhandled` is also implemented. The definition hash writes the factory only when present. `MachineRefusesOthers` sits beside the per-state queries, and Mermaid and Pele draw one machine-level note. Docs and the listed tests. Version 1.0.0-beta.21.
**Effort:** 3 (by-diff, 1066 lines; roster axes general only)
**Reviewer roster:** general
**Session IDs:** Grok session 01a1b5a8-7d6a-7162-801b-900764454390

## Budget (by-diff)

- Lines changed: 1066
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Goal check

The implementer restatement matches the original requirements and the 2026-11-07 additions (the factory sees the active state, SM029 says the proof is the fallback, a dead `OnUnhandled` is a warning, and the machine-wide refusal appears once as a machine-level query and diagram note). No misread.
