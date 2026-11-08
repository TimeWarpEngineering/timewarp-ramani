# Round 2 — general
**Date:** 2026-11-09
**Scope reviewed:** fix delta `0cbe1dc..942fba3` (commit `942fba3`, "fix: keep emitted sequence diagrams valid in
Mermaid"). Files: `source/timewarp-ramani-interactions/{sequence-diagram.cs, interaction-trace.cs,
definition-validator.cs, definition-validator.messages.cs, operand-builder.cs, timewarp-ramani-interactions.csproj}`,
`tests/mermaid-parse/parse-mermaid.mjs`, and the new or changed tests under `tests/timewarp-ramani-interactions-tests/`.

## Summary

The fix pass closes all seven round-1 findings. Each one was checked against the code and with a probe. The
validator change (`ExclusiveAlt`, which compares the operand chains of two events) is correct for nested alts, and
it still rejects par operands, opt, and top-level events. The trace change is narrow and covered by tests. The
emitter's new `Bars` tracker has two problems. It keeps a set, not a count, so it drops nested activations that the
emitter wrote correctly before this pass (a regression). It also restores the fragment-entry activations for every
multi-operand fragment, including `seq` and `strict`, whose operands run one after another and are not alternatives.

## Verification

- `dotnet test tests/timewarp-ramani-interactions-tests`: 30 passed. That run includes the Mermaid 11 parse of both
  fixtures, because `tests/mermaid-parse/node_modules` is installed in this worktree. CI runs `npm ci` and sets
  `RAMANI_REQUIRE_MERMAID=1` (`.github/workflows/workflow.yml:111,144`).
- `ganda repo audit`: passes. `sequence-diagram.cs` is 484 lines, under the 500-line limit.
- A scratch file-based app (`/tmp/r018r2probe/probe.cs`) referenced the interactions project and emitted six probe
  models. `node tests/mermaid-parse/parse-mermaid.mjs` parsed every output (5/5 .mmd files, including a
  hand-written nested-activation file).
- Re-verified the round-1 items:
  - M1: the `altbars` probe re-activates `b` in the else operand. The activation walk stays balanced.
  - M2: `coverage.mmd` writes `Note over user,child` for both the neg fragment and the ref.
  - M3: `break.traces.cs` passes.
  - M4: the `altnest` probe (a delete in an inner alt operand and a signal in the outer else) builds. The `optdel`
    and `pardel` probes still fail with IN003.
  - M5: the participant is `[found] as found`, and Mermaid parses it.
  - M6: the else operand is a bare `else`.
  - M7: `Cover` is `internal`, and `InternalsVisibleTo` is set.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:53
- Description: `Bars.Open` returns early when the lifeline is already active, and `Bars.Close` removes the single
  entry. A lifeline with two open execution specifications therefore gets one bar. The inner reply closes it, and
  the outer reply writes nothing. Probe `nested` is `a->>b c1`, `b->>c c2`, `c->>b c3` (a callback while `b` is
  active), then replies `r3`, `r2`, and `r1`. The emitter writes no `activate b` after `c3`, writes
  `deactivate b` after `r3`, and writes nothing after `r1`. The model has two executions on `b` (`c1/r1` and
  `c3/r3`). The diagram draws one bar that ends at `r3`. Before this pass, `WriteBars` wrote a second
  `activate b` and both deactivates. Mermaid accepts stacked activations: a hand-written nested version parses with
  Mermaid 11. So the M1 fix dropped behavior that was correct and broke the Design-region claim that
  activate and deactivate follow the derived execution specifications. No test covers a nested or recursive
  execution, so the suite did not catch it.
- Suggestion: Count activations per lifeline. A `List<string>` that allows duplicates works: `Open` always adds and
  writes `activate`, and `Close` removes one instance and writes `deactivate` only when one was present. `Restore`
  then compares counts, not membership. Add a nested-callback case to `coverage.mmd` (or a new fixture) so the
  activation walk and the Mermaid parse cover it.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:339 (also :316)
- Description: `WriteBodies` and `WriteGuarded` restore the fragment-entry activations at the start of every
  operand after the first, whatever the operator. That is right for alternatives (alt, and the option operands of
  critical), because Mermaid plays them on one timeline even though only one runs. `seq` and `strict` operands run
  one after another, so an execution that starts in one operand and finishes in the next is one real bar. Probe
  `seqspan` (a seq with `c1` from a to b in operand one and its reply `r1` in operand two) writes `activate b`, then
  `deactivate b` right away at the start of operand two, then `r1` with no bar. Mermaid still parses it, but the
  bar is drawn shorter than the model says.
- Suggestion: Restore only for operators whose operands are alternatives (alt, critical/option, and break or opt
  if they ever get a second operand). Leave the activation state alone between the operands of seq and strict.
  Decide par explicitly. Concatenating par operands matches how the trace player treats par, so no restore there is
  the consistent choice. Record the rule in the Design region.
- Status: open

## Goal / task alignment

The `## Goal (implementer restatement)` second paragraph describes the fix pass accurately: activation restore,
first and last lifeline note span, found and lost ids, break scope, alt-aware IN003 and IN004, the else guard, and
internal `Cover`. It matches round-1 merged M1 through M7 and the original task. No misread.
