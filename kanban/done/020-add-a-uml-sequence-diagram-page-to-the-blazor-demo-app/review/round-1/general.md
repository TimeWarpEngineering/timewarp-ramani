# Round 1 — general
**Date:** 2026-11-28
**Scope reviewed:** branch vs master: `source/timewarp-ramani-interactions-pele/`, `source/timewarp-ramani-blazor/SequenceDiagram.razor` and project/import edits, `samples/ramani-blazor-demo/` (Sequences page, DemoShell, DiagramStage, demo-interactions, csproj, tokens comment), the interaction and Pele test additions and snapshots, releasing guide, readme, third-party notices, slnx, and the dev-cli public-publish refusal text. Evidence screenshots under `evidence/`.

## Summary

The change adds `TimeWarp.Ramani.Interactions.Pele`, which maps an `InteractionDefinition` directly onto a Pele `SequenceDb` (no Mermaid text) and calls `PeleRenderer.RenderSequence` with the same Arial pin as the state and use-case bridges. A `SequenceDiagram` Blazor component mirrors `UseCaseDiagram` (font pin, `MarkupString`, `PeleException` message, reference-change redraw), and the demo gains a `/sequences` page through `DiagramStage` with the posting flow and operator coverage link-compiled from the interaction tests. Risk is low. The mapping handles every operator, create/delete, found/lost/gate ends, uses, and invariants, and the activation tracker restores bars per alt/opt/break/critical operand, which fixes the task 018 reply-after-alt concern for the posting drawing. Snapshot (model text + SVG) and component tests cover the new code, and the packaging docs and refusal text name the new GitHub-only package consistently.

Checked and found correct:

- `Bars.Restore` closes surplus bars and reopens bars the previous operand closed; the posting model snapshot shows `activate ledger` at the else operand (line 14) and the SVG draws that bar separately.
- `CreatedActors` / `DestroyedActors` are keyed to the index of the create/delete message about to be added, so the head and the cross sit on those arrows (visible in `sequences-coverage.png`).
- Pele draws text inside the hard-coded light `rect` tints with `--pele-fg-on-light`, so the neg/ref rectangles stay legible in dark mode.
- `PinFont` copies the same `RenderOptions` property list as `RamaniStateDiagram` and `RamaniUseCaseDiagram`.
- The component aliases `InteractionDefinition` and `_Imports.razor` imports only `TimeWarp.Ramani.Interactions.Pele`, so the Mermaid `SequenceDiagram` emitter does not shadow the component; the test uses an alias for the same reason.
- `operator-coverage.cs` is the exact body that was inline in the Mermaid test, so that fixture assertion is unchanged, not weakened.
- Version stays `1.0.0-beta.26`; Pele stays `1.0.0-beta.3`; no new CSS variables; no `<style>` element.

Recorded gates: `## Results` records `./bin/dev build` (0 errors), the interaction tests (35 passed) and the Pele tests (36 passed) run from their built executables, and `ganda repo audit` (44 passed, 1 pre-existing warning). Those are the two suites the change touches. The checklist line ticks `./bin/dev test`, while Results say the full suite was left to CI; the record states that honestly, so it is not a finding.

Observations, not findings: found, lost, and gate ends draw as ordinary participant lifelines (`outside`, `found`) rather than UML end points; this matches the Mermaid emitter from task 018 and Pele's sequence model. A typed lifeline shows only its class name (`ChartOfAccounts`), the same `as` alias the Mermaid emitter writes.

## Issues

<!-- None. -->
