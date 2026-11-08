# Review framework

## Budget (by-diff)

- Lines changed: 340
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope — task 018

**Date:** 2026-11-09
**Host task:** kanban/in-progress/018-add-a-uml-interaction-sequence-diagram-model-dsl-to-ramani/
**Diff scope:** branch `task/018-add-a-uml-interaction-sequence-diagram-model-dsl-t` vs `master`
(`44021e1..0cbe1dc`; product commit `21c3980`). Covers `source/timewarp-ramani-interactions/`,
`tests/timewarp-ramani-interactions-tests/`, `readme.md`, `glossary.md`,
`documentation/developer/guides/releasing.md`, `tools/dev-cli/endpoints/public-package-publish.cs`,
`timewarp-ramani.slnx`.
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: a fluent UML 2.5.1
Interaction DSL, validator rules IN001 to IN009, a Mermaid `sequenceDiagram` emitter, and posting-flow traces.
**Effort:** 3 (general axis only, per budget)
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), ganda task work review node, 2026-11-09

## Ground rules

- Reviewers are read-only on product code. They write only under `review/round-N/`.
- Severity: bug | suggestion | nit. Status starts as open.
- Do not invent issues to fill space. Zero issues is a valid outcome.
- Address the diff and surrounding call sites. Re-verify falsifiable claims against the repo.
- Prior rounds are immutable. New work goes in `round-(N+1)/`.

## Verification used in round 1

- `dotnet test tests/timewarp-ramani-interactions-tests`: 21 passed.
- `ganda repo audit`: passes.
- Mermaid 11 `mermaid.parse` (scratch install under `/tmp`, jsdom) on both fixtures and on probe text.
- A scratch file-based app under `/tmp` that references the interactions project, to probe trace and validator behavior.

## Round 2

**Diff scope:** fix delta `0cbe1dc..942fba3` (base `review/round-1/base.sha`), product commit `942fba3`.
**Roster / effort:** general, effort 3 (budget: 893 lines changed, turn cap 200).
**Session:** review oracle round 2, Claude Opus 5.5 (claude-opus-5-5), ganda task work review node, 2026-11-09.
**Verification:** `dotnet test tests/timewarp-ramani-interactions-tests` (30 passed, including the Mermaid 11
fixture parse). `ganda repo audit` passes. A scratch file-based app at `/tmp/r018r2probe` emitted six probe
models, and `tests/mermaid-parse/parse-mermaid.mjs` parsed every output.

## Round 3

**Diff scope:** fix delta `942fba3..7633911` (base `review/round-2/base.sha`), product commit `7633911`.
**Roster / effort:** general, effort 2 (budget: 340 lines changed, turn cap 120).
**Session:** review oracle round 3, Claude Opus 5.5 (claude-opus-5-5), ganda task work review node, 2026-11-09.
**Verification:** `dotnet test tests/timewarp-ramani-interactions-tests` (33 passed, including the Mermaid 11
fixture parse). `ganda repo audit` passes. A scratch file-based app at `/tmp/r018r3probe/app` emitted six probe
models, and Mermaid 11 parsed all six. A negative control showed that the parser rejects a deactivate with no open
bar.
