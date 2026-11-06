# Review framework

## Budget (by-diff)

- Lines changed: 137
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-06
**Host task:** kanban/in-progress/001-spike-the-ramani-class-model-dsl-with-the-journal-entry-aggregate-as-the-phase-0-example/
**Diff scope:** branch `task/001-spike-the-ramani-class-model-dsl-with-the-journal` vs `master` (merge base), commit 9aec219 plus the kanban land commit 0df3a1f
**Plan / brief:** `## Goal (implementer restatement)` and `## Requirements` in task.md. Spike of the class-model DSL: builder, DefinitionValidator (CM001 to CM004), source generator, Pele renderer, and the LedgerModel traces.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle claude-opus-5-5 (this session, under ganda task work). Implementer 01a1ad33-0b5b-71d1-9c1e-29c58b417249 (grok-4.7).

## Ground rules

- Reviewers are read-only on product code. They write only under `review/round-N/`.
- Severity: bug | suggestion | nit. Status starts as open.
- Do not invent issues to fill space. Zero issues is a valid outcome.
- Address the diff and the call sites around it. Re-check falsifiable claims against the repo.
- Prior rounds are immutable. New work goes in `round-(N+1)/`.

## Method (round 1)

- `./bin/dev test`: 12 tests pass.
- `ganda repo audit`: exit 0.
- Behavioral probes in a scratch console project under `/tmp/review-001-probe`, outside the product tree. It references the DLLs the test build produced and runs the builder, the generator (in-process `CSharpGeneratorDriver`) and the Pele renderer on inputs the suite does not cover. Probe output is quoted in `round-1/general.md`.

## Method (round 2)

- Scope: the fix delta `0df3a1f..6979b8d`.
- `./bin/dev test`: 29 tests pass. `ganda repo audit`: passes.
- Probes in `/tmp/review-001-probe2`, using the same DLL references. The results are quoted in `round-2/general.md`.

## Method (round 3)

- Scope: the fix delta `6979b8d..4841741`. Effort 1, general reviewer, turn cap 80.
- `./bin/dev test`: 30 tests pass.
- Probes in `/tmp/review-001-probe3` (Q1 to Q3), using the same DLL references. The results are quoted in `round-3/general.md`.

## Method (round 4)

- Scope: the fix delta `4841741..e3a6e23`. Effort 1, general reviewer, turn cap 80.
- `./bin/dev test`: 31 tests pass. `ganda repo audit`: passes.
- Checked by reading the code that the sanitizer stays injective under `OrdinalIgnoreCase`. The new driver test covers the round-3 Q2 pair, so no scratch probe was needed.
