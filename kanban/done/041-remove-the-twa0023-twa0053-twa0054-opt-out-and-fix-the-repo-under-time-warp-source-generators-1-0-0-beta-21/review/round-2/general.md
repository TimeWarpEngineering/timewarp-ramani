# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** the round-1 fix delta: commit 5615e6d (70 files, comment text only) and the
kanban land 72c212d (one `## Session` line), against `review/round-1/merged.md` and the updated
`## Results` / `### Gates` record.

## Summary

5615e6d changes only `//` comment lines in `source/` and `tests/`. No code, attribute, pragma,
`NoWarn` or test assertion changed, so the round-1 "no suppression" and assertion-balance checks
still hold. M1, M2 and M3 are fixed as their disposition notes say. One new defect: removing an
id-only parenthetical that sat at the start of a wrapped line in `refusal-model.cs` left a line that
begins `//.`, and the sentence before it still names the pre-rename member `ReasonFactory`.

## Re-verification of round-1 findings

- **M1 fixed.** Targeted check (read-only, not a gate): a shell loop over every `.cs` file changed
  on the branch that lists each `// Name:` Design label whose `Name` appears on no non-comment line
  of the same file. Output: `machine-validator.cs: Hierarchy` and `dev.cs: Usage`, both section
  headings, as `### Gates` records. A second `rg`-style scan of comment lines for dotted references
  to pre-rename members (`State.Entry`, `Transition.Guard`, `MachineConfiguration.Empty`,
  `StateMachineDefinition.RefuseOthers`, `MachineStep.Outcome`, `Association.End1`, and the rest of
  the Results rename list) found none.
- **M2 fixed.** About 50 id-only parentheticals are gone; `## Results` now says which task ids stay
  (`Task 012:`, `060-007 review M9`, `(060-004 decision)`), which matches what remains in the tree.
- **M3 fixed.** `machine-configuration.cs` `History` row is aligned; `machine-journal-row.cs`
  `NodeId` and `Read` text read correctly; both "Initializes a new instance" restatements are gone.

## Issues

### Issue 1 — Severity: nit
- File: source/timewarp-ramani-generators/models/refusal-model.cs:10
- Description: The M2 fix removed `(task 034)` from the start of line 11 and left `//. It is null
  for a constant row, ...`: a comment line that begins with a stray period. The sentence it ends,
  on line 10, says "ReasonFactory is set instead", but the record parameter is now
  `ReasonFactoryActivityModel` (line 23). `## Results` says in-text member references follow the
  new names, so this one line contradicts it.
- Suggestion: Rewrite lines 10–11 as one sentence, for example:
  `// Reason is the constant text. ReasonFactoryActivityModel is set instead when the row is`
  `// `.Refuse<T>(Func<TContext, string>)`; it is null for a constant row, so a machine that declares`
  `// none compares and hashes as before.`
- Status: open
