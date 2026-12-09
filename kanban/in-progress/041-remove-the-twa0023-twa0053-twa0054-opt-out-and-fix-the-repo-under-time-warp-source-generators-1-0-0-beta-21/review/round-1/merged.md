# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani/i-restorable-machine.cs:38
- Description: Design-region member labels written by the comment move still name the
  pre-rename members (about 37 across the sources: `Configuration:`, `StepObserver:`, `Empty:`,
  `SignalPayloadOptions:`, `Id:`, `Entry:`, `Exit:`, `Guard:`, `End1:`, `Definition:` and so on),
  and some body text cites removed members (`MachineConfiguration.Empty`). The region is now the
  only home of this member text, so those labels point at nothing.
- Suggestion: Relabel to the current member names using the Results rename list as the map;
  rerun the label loop in `general.md` Issue 1 and expect only the `tools/dev-cli/dev.cs` `Usage`
  heading.
- Source: general
- Disposition notes: Relabeled every stale Design label to the renamed member (37) and updated in-text references (State.RefuseOthersDelegate, State.DoActivityDelegate, State.SubmachineType, MachineConfiguration.EmptyMachineConfiguration, MachineRefuseOthersActivityModel, MachineConfiguration/MachineStepObserver in the emitter Design, RunCtx.OracleOutcome). The label loop now prints only the Hierarchy and Usage section headings.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani/uml/state.cs:67
- Description: `## Results` says parenthesized task ids left region text, and the Goal
  restatement's acceptance says task ids leave region text. About 126 comment lines still carry a
  parenthesized task id (for example `(task 008)` in `uml/state.cs:67` and `:71`, `060-007` in
  `machine-step-outcome.cs:32`, both in member text this change wrote). TWA0054 does not flag
  these, so the build is clean, but the Results claim is wrong.
- Suggestion: Remove the ids (at least from member text this change wrote), or correct
  `## Results` to say only what TWA0054 flags was removed. State the choice in Results.
- Source: general
- Disposition notes: Removed every parenthetical that held only a task id (about 50 lines, including state.cs and state-machine-definition.cs member text) and the `; 060-007` in machine-step-outcome.cs. Results now says the TWA0054-reported text and id-only parentheticals left, and that task ids inside a longer reference stay.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani/machine-configuration.cs:14
- Description: Garbled converted Design text: the `History` row of the `ActiveStates`/`History`
  table lost its alignment; `machine-journal-row.cs:16` reads "Formats the node id of step step of
  machine machineName."; "Initializes a new instance of the X class." restatements remain (for
  example `machine-history-slot.cs:18`).
- Suggestion: Realign the table, rewrite the `NodeId` sentence, drop the restatements.
- Source: general
- Disposition notes: Realigned the History table row, rewrote the NodeId and Read lines of machine-journal-row.cs, dropped the two `Initializes a new instance of the X class` restatements (machine-history-slot.cs, machine-submachine-slot.cs).

## Duplicates / conflicts

- None; one reviewer.

## Verified without findings

- No suppression added: `#pragma warning disable` 15 → 15, `NoWarn` 9 → 9, no `SuppressMessage`
  or `[TypeStemIdentifier]`; the three `.editorconfig` lines and three baseline entries are gone.
- Journal wire names preserved (`signal`, `activeConfiguration`, `outcome`, slot `configuration`);
  `MachineJournalJsonContext` serializes only `MachineStepResult`, and the old-shape row tests
  still pin them.
- `OnUnhandled` state-parameter naming handles keywords (`@`) and the `signal` clash.
- Test-assertion balance 1974/1974 `.Should*` lines and 44/44 test methods; snapshot and
  definition-hash changes carry the stated reason (renamed behavior text) in Results.
- `tools/dev-cli` endpoints: no Nuru route option or parameter renamed.
- Documentation (`*.md` outside kanban) names no renamed member.
- CS1591 decision recorded in Results; public renames listed per package.

## Evidence

No screenshots were listed for this review; none viewed.
