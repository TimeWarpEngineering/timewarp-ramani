# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch vs master, all 475 files; close reading of `.editorconfig`, the
suppression baseline, `source/timewarp-ramani-taratibu/`, the `source/timewarp-ramani/` journal and
configuration records, the generator emit of the `IRestorableMachine` members and `OnUnhandled`,
`tools/dev-cli`, the test-assertion balance and the generator snapshots; spot reads elsewhere.

## Summary

The opt-out is gone and nothing replaced it: `#pragma warning disable` (15) and `NoWarn` (9)
counts are the same on master and HEAD, and no `SuppressMessage` or `[TypeStemIdentifier]` was
added. The journal wire contract holds: `MachineStepResult` keeps `signal`, `activeConfiguration`
and `outcome` through `JsonPropertyName`, `MachineSubmachineSlot.MachineConfiguration` keeps
`configuration`, and the existing wire tests (`step-outcome-wire.cs`, `review-loop-journal.traces.cs`
reading a pre-rename row) still pin those names. The generator's `OnUnhandled` parameter name
handles a C# keyword and a `signal` clash. Test assertions balance (1974 removed / 1974 added
`.Should*` lines, 44/44 test methods), and the snapshot and definition-hash changes have the reason
stated in Results. The public renames are listed in Results. Documentation pages name no stale
member. The open issues are about the Design text the mechanical moves left behind: member labels
that name pre-rename members, task ids the Results say were removed, and some garbled converted text.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-ramani/i-restorable-machine.cs:38
- Description: The comment move (commit 3263f50) wrote Design-region member labels under the old
  member names, and the TWA0023 rename (commit 545bbae) did not update them. About 37 labels in
  shipped and generator sources now name members that no longer exist, and some body text names
  removed members. Examples: `i-restorable-machine.cs:38` `Configuration:` and `:41` `StepObserver:`
  (now `MachineConfiguration` / `MachineStepObserver`), with `:39` citing `MachineConfiguration.Empty`
  (now `EmptyMachineConfiguration`); `machine-configuration.cs:38` `Empty:`;
  `machine-journal-options.cs:12` `SignalPayloadOptions:`; `uml/state.cs` `Id:`, `Entry:`, `Exit:`,
  `DoActivity:`, `Submachine:`, `RefuseOthers:`; `uml/transition.cs` `Guard:`, `Effect:`;
  `uml/region.cs` `Initial:`, `History:`; `classes/uml/association.cs` `End1:`, `End2:`, `Kind:`;
  `trace-coverage.cs` `Definition:`. The Design region is now the only place this member text
  lives, so a label that names no member points a reader (or an agent) at nothing.
  Targeted check (not a gate): a shell loop over the changed `source/**/*.cs` files that lists each
  `// Name:` Design label whose `Name` appears in no non-comment line of the same file. It printed
  38 hits; `tools/dev-cli/dev.cs: Usage` is a section heading, not a member, and is not counted.
  The loop misses labels whose old name still appears elsewhere in the file (for example
  `machine-configuration.cs` `Empty:`), so the real count is a little higher.
- Suggestion: Relabel every Design member label and in-text member reference to the current
  member name (the Results rename list is the map). Rerun the same loop and expect only the
  `dev.cs` `Usage` heading.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-ramani/uml/state.cs:67
- Description: `## Results` says "TWA0054: parenthesized task ids and since/until dates left region
  text", and the Goal restatement's acceptance says "dated text (task ids, since/until dates)
  leaves region text". Neither is true of the tree: about 126 comment lines under `source`,
  `tests`, `samples` and `tools` still carry a parenthesized task id, and about 454 lines carry a
  `NNN-NNN` or `task NNN` id in any form. Examples: `uml/state.cs:67` and `:71` `(task 008)`;
  `machine-step-outcome.cs:32` `(...; 060-007)`; `machine-step-outcome.cs:5` `060-005 accepts...`;
  `machine-history-slot.cs:15` `060-006.`; `samples/ramani-aot-host/host-program.cs:20`
  `(task 060-003)`. Some of these sit in member text this change wrote (state.cs:67/71,
  machine-step-outcome.cs:32), so the change added them to region text. The build is clean only
  because TWA0054 does not flag these forms; the task asks to fix what the rule reports, so the
  rule is satisfied, but the Results claim is wrong.
- Suggestion: Either remove the task ids from region text (at least the ones this change wrote into
  new member text), or correct `## Results` to say that only what TWA0054 flags was removed and
  that bare and `(task NNN)` ids remain. Say which in Results.
- Status: open

### Issue 3 — Severity: nit
- File: source/timewarp-ramani/machine-configuration.cs:14
- Description: The mechanical conversion left garbled Design text in a few places.
  `machine-configuration.cs:14` drops the column alignment of the `ActiveStates` / `History` table
  (`History one MachineHistorySlot per ...` while its continuation lines keep the 18-column indent).
  `source/timewarp-ramani-taratibu/machine-journal-row.cs:16` reads "Formats the node id of step
  step of machine machineName." (the `paramref` turned into a bare word). `machine-history-slot.cs:18`
  and similar keep "Initializes a new instance of the X class." restatements, which the Results
  say were dropped as short restatements.
- Suggestion: Restore the table alignment, rewrite the `NodeId` line (for example "Formats the
  node id of a machine's step."), and drop the "Initializes a new instance" restatements.
- Status: open
