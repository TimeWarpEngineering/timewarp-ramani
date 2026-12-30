# Work

## Goal (implementer restatement)

Design a lightweight C#-native unified Model, Package ownership, focused Diagram Views, and cross-diagram links layer for TimeWarp.Ramani, plus the read and projection contract for TimeWarp.Ramani.Roslyn, TimeWarp.Ramani.DevTools, and timewarp-dev-tools-app, using timewarp-financial as the concrete example. This pass locks the DSL and the contract. It does not implement the runtime, Roslyn, or DevTools packages.

- Inventory current timewarp-ramani builders (Classes, StateMachine, Interactions, UseCases, Packages, Roslyn, DevTools) and timewarp-dev-tools-app ModelIndex and ModelWorkspace as the evidence matrix.
- Draft rfc/rfc.md with concrete timewarp-financial C# DSL sketches and the 5 numbered decisions (options, trade-offs, author leans).
- Collect independent multi-model reviewer ballots (including an adversarial review) under ## Reviewer opinions in rfc/rfc.md.
- Re-verify falsifiable claims against the codebase and complete the tally table in rfc/rfc.md.
- Fold unanimous decisions into an authoritative design spec under documentation/ (or pause for maintainer resolution on any dissent) and outline the ordered implementation breakdown (timewarp-ramani, then timewarp-dev-tools-app, then timewarp-financial).

## Session

- RFC oracle: Grok, ganda task-work body tw-rfc-ballot (2026-12-30)
- Ballot: Claude Opus 5.6, `claude -p`, 2026-12-30
- Ballot: Codex adversarial, model gpt-6.3-astra, session `01a2c5b7-3511-7f12-a389-6338f6ed556d`, 2026-12-30
- Ballot: Grok reviewer subagent, 2026-12-30

## Notes

- `rfc/rfc.md` holds the evidence, the five decisions, the three ballots, the re-verification, and the tally.
- Decisions 1, 2, and 5 are 3–0 for option A. Decisions 3 and 4 dissent. Nothing is folded into `documentation/`. No child task is reserved.
- Maintainer decides whether an interaction lifeline is a package dependency, and whether a Roslyn reading errors when the linked machine chain is absent from that compilation.

## Results

The ballot is in `rfc/rfc.md`. Decisions 1, 2, and 5 are 3–0 for option A. Decisions 3 and 4 dissent, so this walk does not write `documentation/` and does not reserve a child task. `ganda repo audit --fix` set the package version in `source/Directory.Build.props` from `1.0.0-beta.39` to `1.0.0-beta.40`.

### How to validate

**Smoke**

Open `kanban/to-do/091-design-unified-uml-model-package-ownership-focused-diagram-views-and-cross-diagram-links/rfc/rfc.md` and read the tally table.

**Expect**

Decisions 3 and 4 are marked dissent. Checklist item 5 in `task.md` is still open. There is no `documentation/unified-model.md`.

**Automated**

`./bin/dev build` — exit 0, 0 errors (2026-12-30). No test file was added or edited, so no test file was run.
`ganda repo audit --fix` — 50 passed, 0 failed, 3 warnings.

**Not in scope:** the `TimeWarp.Ramani.Model` runtime, the Roslyn reader, and the DevTools reader.

## Spec corrections

- The brief says five diagram builders. `RamaniModelKind` has six values. `ObjectModel` is the sixth and stays out of this design. The five named in the brief are the ones the decisions cover.
- The brief's example paths `features/ledger/`, `features/rea-events/`, and `features/reconciliation/` are not on the task 016 tree. The package model binds those names as namespaces. The nine chains live in `financial-models/`.
- "Include edges only" on the use-case model was wrong. The file has 26 `Associate` edges and 6 `Include` edges. Corrected in the RFC evidence row.

## Blocked

2026-12-30: A maintainer must resolve two dissents in rfc/rfc.md before fold-in. Decision 3: is an interaction lifeline that names a package a Depends edge (author A), or participation that does not require one (Opus and Codex)? On the task 016 edges, RecordAndPostEvent names both ReaEvents and Ledger while only ReaEvents → Ledger is declared, so both directions are a PK005 cycle unless allowCycle. Decision 4: when the Roslyn compilation does not contain the linked Machine.Named chain, is that an error (author A) or only an error when the compilation is complete enough to prove the machine is absent (Codex)? A one-file read cannot see journal-entry-machine.cs.
