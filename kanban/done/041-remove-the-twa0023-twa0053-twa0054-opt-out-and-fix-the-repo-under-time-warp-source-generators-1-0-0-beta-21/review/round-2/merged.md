# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani/i-restorable-machine.cs:38
- Description: Design member labels named pre-rename members (round 1).
- Source: general (round 1)
- Disposition notes: Re-verified in round 2: the label loop prints only the `Hierarchy` and
  `Usage` section headings, and no comment line cites a pre-rename member as `Type.Member`.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani/uml/state.cs:67
- Description: `## Results` claimed task ids left region text while about 126 lines kept them
  (round 1).
- Source: general (round 1)
- Disposition notes: Re-verified in round 2: id-only parentheticals are gone and `## Results` now
  names the ids that stay. See M4 for one line the removal garbled.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani/machine-configuration.cs:14
- Description: Garbled converted Design text (round 1).
- Source: general (round 1)
- Disposition notes: Re-verified in round 2: table row aligned, `NodeId`/`Read` rewritten,
  restatements dropped.

### M4 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-generators/models/refusal-model.cs:10
- Description: The M2 fix removed `(task 034)` from the start of line 11 and left a comment line
  that begins `//. It is null for a constant row, ...`. The sentence it ends (line 10) says
  "ReasonFactory is set instead", but the record parameter is now `ReasonFactoryActivityModel`
  (line 23), which contradicts the `## Results` claim that in-text member references follow the new
  names.
- Suggestion: Rewrite lines 10–11 as one sentence that names `ReasonFactoryActivityModel` and has
  no leading period, for example: "Reason is the constant text. ReasonFactoryActivityModel is set
  instead when the row is `.Refuse<T>(Func<TContext, string>)`; it is null for a constant row, so a
  machine that declares none compares and hashes as before."
- Source: general
- Disposition notes: Fixed in the round-2 fix pass: lines 10-12 are one sentence naming
  `ReasonFactoryActivityModel`, with no leading period. Six other comment lines the same removal
  left starting with `// ,` or `// ).` were fixed too (listed in task.md `## Review` notes).

## Duplicates / conflicts

- None; one reviewer. M4 is new in round 2 (introduced by the M2 fix).

## Verified without findings

- 5615e6d touches only `//` comment lines; no code, attribute, pragma, `NoWarn` or assertion line
  changed, so the round-1 suppression and assertion-balance checks still hold.
- 72c212d adds one `## Session` line to `task.md`.
- The fix pass recorded its gates in `### Gates` (build clean of the three rules; the two test
  projects that cover the edited files pass). A comment-only change needs no wider record.

## Evidence

No screenshots were listed for this review; none viewed.
