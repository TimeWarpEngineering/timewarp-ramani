# Round 3 — general
**Date:** 2026-11-09
**Scope reviewed:** fix delta `942fba3..7633911` (commit `7633911`, "fix: stack sequence activations and keep bars
across seq"). Product files: `source/timewarp-ramani-interactions/sequence-diagram.cs`,
`tests/timewarp-ramani-interactions-tests/mermaid/sequence-diagram.cs`, and
`tests/timewarp-ramani-interactions-tests/fixtures/coverage.mmd`.

## Summary

The fix pass closes M8 and M9. `Bars` now keeps one entry for each open activation, so a lifeline can be in the
list more than once. `Open` always writes `activate`. `Close` writes `deactivate` only when it removes an entry.
`Restore` compares counts: it closes the surplus and reopens what is missing. Alt, opt, break, and critical restore
the entry counts on each later operand. Seq, strict, par, loop, and the rect operators do not. The Design region
and the task Notes state that rule. Stacked activations and bars that cross a seq, strict, or par boundary are now
written. Every probe output still parses with Mermaid 11. No new issues.

## Verification

- `dotnet test tests/timewarp-ramani-interactions-tests`: 33 passed. The run includes the three new tests
  (`Callback_Should_StackASecondActivation`, `SequentialOperands_Should_KeepABarAcrossTheBoundary`,
  `AlternativeOperands_Should_RestoreTheEntryCounts`) and the Mermaid 11 fixture parse.
- `node tests/mermaid-parse/parse-mermaid.mjs tests/timewarp-ramani-interactions-tests/fixtures`: `parsed 2/2`.
  The `coverage.mmd` fixture now has the `c1`/`c2`/`c3` callback with stacked `activate service`.
- `ganda repo audit`: passes. `sequence-diagram.cs` is 499 lines, under the 500-line limit.
- I wrote a scratch file-based app (`/tmp/r018r3probe/app/probe.cs`) that references the interactions project and
  emits six models. Mermaid 11 parsed all six (`parsed 6/6`):
  - `altstack`: a callback on an already active `b` in each alt operand. Each operand writes its own
    `activate b` and `deactivate b`, and the outer `r1` deactivates the entry bar.
  - `self`: a recursive self call `b->>b` while `b` is active stacks a second bar. Both replies deactivate.
  - `paralt`: a bar opens in par operand one. An alt inside operand two closes it in the first branch and
    reopens it with `activate b` in the else branch, because the alt restores the counts from its own entry.
  - `loopout`: a call inside a loop and its reply after the loop keep one bar.
  - `critstrict`: a strict nested in a critical keeps its bar across the strict operands. The option operand's
    `Restore` leaves the entry count alone, and `r0` deactivates.
  - `altleak`: covered under Observations.
- A negative control (`deactivate b` with no open bar) fails the parser with "Trying to inactivate an inactive
  participant". So a `parsed` result does show that the activation walk stays balanced.
- Re-verified the round-2 items:
  - M8: the `nested` callback writes `activate b` twice and `deactivate b` twice. The outer deactivate follows
    `r1`. A test and the coverage fixture cover it.
  - M9: in seq, strict, and par, the `deactivate b` comes after `r1`. In alt and critical, `b` is closed before the
    second operand. A test covers each case.
- `WriteBars` still opens or closes a lifeline once per message. Executions come from `reply -> ReplyTo`
  (`interaction-builder.cs:359`), so each reply finishes exactly one execution, and the `closed` set changes
  nothing there. The `opened` set does matter: it stops the two replies to `Post` from opening two bars at `Post`.
  This rule is intentional and documented.

## Observations (not findings)

- `altleak`: a callback `c3` is sent in alt operand one only, and its reply `r3` comes after the alt. The counts
  then close the outer bar at `r3`, and `r1` writes nothing. The diagram is valid Mermaid. The outer bar is drawn
  ending at `r3`, not at `r1`. The model itself is questionable, because `r3` replies to a call that the else path
  never sends. Set tracking (before M8) drew the same thing, so this pass did not introduce it. Tracking each
  execution by name would draw it more faithfully. That is a possible follow-up, not a defect in this delta.

## Issues

None.

## Goal / task alignment

The third paragraph of `## Goal (implementer restatement)` describes this pass. It covers stacked bars for a
callback or recursion, a deactivate only while the count is above zero, a restore for alt, opt, break, and critical
only, bars that stay open across seq and strict, par concatenated like the trace player, and the nested callback in
the coverage fixture. That matches round-2 M8 and M9 and the original task's activate and deactivate requirement.
No misread.
