# Round 1 — general
**Date:** 2026-11-09
**Scope reviewed:** same as the framework (branch vs master, `21c3980`)

## Summary

The change adds `TimeWarp.Ramani.Interactions`. It has a fluent builder, an immutable `InteractionDefinition`,
validator rules IN001 to IN009 with one failing-input test each, a Mermaid `sequenceDiagram` emitter with two
fixtures, a trace player, and the posting-flow example. The implementation matches the goal restatement and the
task. Tests pass (21/21) and `ganda repo audit` passes. All files are under 500 lines.

The main risk is the emitter. The committed `fixtures/posting.mmd`, the headline example, does not render in
Mermaid 11. Mermaid fails with `Trying to inactivate an inactive participant (ledger)`. The fixture test only
compares text, so it cannot catch output that is not valid Mermaid. A note over more than two lifelines is also
a parse error. The trace player's `break` handling contradicts the behavior recorded in task Notes. Two
validator rules give false positives across mutually exclusive alt operands.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:177 (WriteBars); fixture tests/timewarp-ramani-interactions-tests/fixtures/posting.mmd:19,22
- Description: Each reply writes `deactivate` for the execution it closes. In the posting flow, both alt operands
  reply to `Post` (`Posted` and `Rejected`). The emitter therefore writes `deactivate ledger` in the first operand
  and again in the `else` operand. Mermaid evaluates alt operands in sequence, so the second `deactivate` hits an
  inactive participant. `mermaid.parse` (Mermaid 11) on the committed `posting.mmd` throws
  `Trying to inactivate an inactive participant (ledger)`. The requirement is to emit Mermaid `sequenceDiagram`
  text, and the headline example output does not render.
- Suggestion: Track the activation state while emitting. At the start of each later operand of an alt, critical,
  par, and similar fragments, restore the state from fragment entry (for example, emit `activate ledger` again
  before the `else` body). Or emit a deactivation only while the lifeline is active. Regenerate `posting.mmd`.
  If possible, add a check that the emitted activate and deactivate lines stay balanced along the emitted order,
  because the text-equality fixture cannot catch this class of error.
- Status: open

### Issue 2 — Severity: bug
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:224,280-311,323
- Description: `NoteTargets` collects every sender and receiver in a fragment, and `WriteUse` joins every lifeline
  of an InteractionUse. Both write `Note over a,b,c: ...`. Mermaid's `note over` takes one participant or a pair.
  Probe: `Note over a,b,c: three` gives `Parse error on line 5` in Mermaid 11. A valid model, such as a neg/seq/
  strict/ignore/consider/ref fragment whose messages touch three lifelines or a `Use` over three lifelines,
  produces a diagram that does not parse.
- Suggestion: Write at most two names: the first and last covered lifelines in participant declaration order, so
  the note spans the covered range. Add a three-lifeline case to the coverage fixture.
- Status: open

### Issue 3 — Severity: bug
- File: source/timewarp-ramani-interactions/interaction-trace.cs:103-108,175,193
- Description: The task Notes say "A `break` stops the enclosing operand." The trace player instead propagates
  `Broke` through every enclosing alt and opt scope up to the top level, so it stops the rest of the whole
  interaction. Probe: a top-level alt operand `yes` has `Break("stop", ...)` (message `halted`) followed by
  `skipped`, and the alt is followed by top-level `after`. With `yes` and `stop` taken, `Play` returns `halted`.
  The expected trace is `halted, after`. `PlayAlt` returns the nested `PlayScope` result with `Broke` still set,
  and `PlayOptional` ORs `played.Broke`. Loop and par discard it, so the behavior is also inconsistent by
  operator.
- Suggestion: Consume the break at the scope that directly encloses the break fragment. `PlayScope` can return
  early with `Broke`, but `PlayAlt` and `PlayOptional` (for opt) should return `Broke = false` to their caller,
  and only the break fragment itself should report `Broke = true`. Add a trace test for a break nested in an
  alt operand followed by a top-level message.
- Status: open

### Issue 4 — Severity: suggestion
- File: source/timewarp-ramani-interactions/definition-validator.messages.cs:100-178
- Description: IN003 and IN004 compare occurrence order in flat declaration order and ignore operands. Two
  operands of one alt are mutually exclusive, but the rules treat them as sequential. Probes: a delete of `b` in
  one alt operand and a signal to `b` in the `else` operand fails IN003. A create of `b` in each of two alt
  operands fails IN004 on the second create. Both models are well-formed, but `Build` throws.
- Suggestion: Make the two rules operand-aware: skip pairs that sit in different operands of the same alt.
  Otherwise, record the limitation under task Notes, Open questions, and in the validator Design region, and
  mark this item wontfix.
- Status: open

### Issue 5 — Severity: nit
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:156-167
- Description: A found or lost message with no gate is drawn from or to the synthetic participant `Found` or
  `Lost`. If the interaction also declares a lifeline named `Found` or `Lost`, the synthetic end is merged with
  that lifeline. Probe: lifeline `Found` plus `Found("f", "b")` emits `Found-)b: f` from the real lifeline.
- Suggestion: Choose a synthetic name that cannot collide with a declared lifeline, or have the builder reject
  those names. Mention the result in the emitter Design region.
- Status: open

### Issue 6 — Severity: nit
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:244-246
- Description: An operand added with `FragmentBuilder.Else` stores the guard `else`. `WriteGuarded` then writes
  `else else`, and Mermaid shows the label "else".
- Suggestion: When the keyword is `else` and the guard is `else`, omit the guard text.
- Status: open

### Issue 7 — Severity: nit
- File: source/timewarp-ramani-interactions/operand-builder.cs:4-6,89-106
- Description: Public `OperandBuilder.Cover` exists, per its Design region, so that a test can put one message
  in two operands to reach IN005. That makes an ill-formed model part of the public authoring surface: UML gives
  each message one enclosing operand.
- Suggestion: Make `Cover` internal and use `InternalsVisibleTo` for the IN005 test, or construct the failing
  definition directly in the test. Or keep `Cover` and record why it is public.
- Status: open
