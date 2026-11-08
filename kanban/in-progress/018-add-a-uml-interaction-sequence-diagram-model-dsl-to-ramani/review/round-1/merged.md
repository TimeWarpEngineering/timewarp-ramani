# Round 1 — merged findings
**Date:** 2026-11-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 3 | 0 |

## Issues

Full description, probe evidence, and suggestion for each item are in `general.md` (Issue N = MN).

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:177; fixtures/posting.mmd:19,22
- Description: Both alt operands reply to `Post`, so `deactivate ledger` is written twice. Mermaid 11 rejects
  the committed `posting.mmd` with `Trying to inactivate an inactive participant (ledger)`.
- Suggestion: Track the activation state, and restore it at the start of each later operand (or deactivate only
  while active). Regenerate the fixture, and add a balance check the text fixture cannot provide.
- Source: general
- Disposition notes: fixed. Each operand after the first restores the activations that were open at the fragment entry, and a deactivate is written only while that lifeline is open. `posting.mmd` activates `ledger` again in the else operand. `ActivationBalance` walks the emitted text, and Mermaid 11 parses both fixtures.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:224,280-311,323
- Description: `Note over a,b,c` is written for fragments and uses that cover more than two lifelines. Mermaid
  accepts one participant or a pair. Three names are a parse error.
- Suggestion: Write the first and last covered lifelines in declaration order. Add a three-lifeline fixture case.
- Source: general
- Disposition notes: fixed. Notes and ref frames name the first and last covered lifeline in declaration order. The coverage fixture's neg fragment and its use cover `user`, `service`, and `child`, and both notes are `Note over user,child`.

### M3 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-interactions/interaction-trace.cs:103-108,175,193
- Description: A break inside an alt or opt operand stops the whole interaction rather than its enclosing
  operand, which contradicts task Notes. Probe trace: `halted`. Expected: `halted, after`.
- Suggestion: Consume `Broke` at the directly enclosing scope. Alt and opt return `Broke = false`. Add a trace test.
- Source: general
- Disposition notes: fixed. `PlayAlt` and an opt `PlayOptional` return `Broke = false`. A break fragment still returns `Broke = true`, so the enclosing operand stops. `BreakInsideAlt_Should_StopTheOperandAndContinueAfter` expects `halted, after`. The opt and top-level cases are covered too.

### M4 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani-interactions/definition-validator.messages.cs:100-178
- Description: IN003 and IN004 use flat declaration order, so they reject well-formed models that delete or
  create a lifeline in one alt operand and use or create it in a sibling operand.
- Suggestion: Make both rules alt-operand-aware, or document the limitation in Notes and the Design region and
  mark this item wontfix.
- Source: general
- Disposition notes: fixed. IN003 and IN004 skip a pair whose operands diverge inside the same alt. A later event in the same operand, and a top-level event after the alt, still fail. `DeleteInOneAltOperand_Should_AllowAMessageInTheOther` and `CreateInEachAltOperand_Should_Build` cover the probes.

### M5 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:156-167
- Description: The synthetic `Found` and `Lost` participants collide with a declared lifeline of the same name.
- Suggestion: Choose a non-colliding name, or reject the reserved names in the builder.
- Source: general
- Disposition notes: fixed. The synthetic ids are `[found]` and `[lost]`, aliased `found` and `lost`. They are not identifiers, so a lifeline named Found or Lost stays separate. `FoundAndLostNames_Should_StayOffADeclaredLifeline` covers that, and Mermaid 11 parses the aliases.

### M6 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:244-246
- Description: An `Else` operand is written as `else else`.
- Suggestion: Omit the guard when it equals the `else` keyword.
- Source: general
- Disposition notes: fixed. When the keyword is `else` and the guard is `else`, the guard text is omitted. The coverage fixture's `Else` operand is a bare `else`.

### M7 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-interactions/operand-builder.cs:89-106
- Description: Public `Cover` exists only so a test can reach IN005, and it lets users author an ill-formed model.
- Suggestion: Make it internal, with `InternalsVisibleTo` or a direct definition in the test, or document why it
  is public.
- Source: general
- Disposition notes: fixed. `OperandBuilder.Cover` is internal. `InternalsVisibleTo` names `timewarp-ramani-interactions-tests`, which is how the IN005 test still reaches it.

## Duplicates / conflicts

- None. One reviewer. M1 and M2 share the root cause that a text-equality fixture does not prove Mermaid
  validity. They are kept separate because the fixes differ.

## Goal / task alignment

The `## Goal (implementer restatement)` matches the task requirements: builder, UML types, IN001 to IN009 with
failing-input tests, the export-only emitter, the posting example with traces, the package layout in Notes, and
no Pele adapter. No misread was recorded.
