# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a864bd54ddcd201fc63058f075232871d9c396e4..669e88f2d12e9c7b82b33f9b133c9c649dbd236c
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:40

Opportunity. The parity table compared only 13 failing rules, and a row passed on any SM023 in its tree. Fixed in bc10ed7: 34 rows were added for the rules round 1 listed, and each row asserts its own source file, the expected diagnostic id and a rule-specific message fragment. The rows are still present and unweakened after fix pass 3.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note for ReadName was out of date and ReadConstantName had none. Fixed in bc10ed7: one note covers both helpers and says that `what` names the kind of name in the SM012 message. Fix pass 3 did not touch this file.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:89

Opportunity. Rules enforced by both Build() and the generator that round 1 did not list had no parity row. Fixed in a1066ae: 28 rows (lines 89-116) cover each group round 2 listed: duplicate vertex names, undeclared choice, junction and entry point targets, a machine initial on a substate, missing initials (SM004), a transition into another orthogonal region (SM011), completion and ViaExit transitions with no target, local, choice and junction violation targets, all eleven calls RejectedOnSubmachine names, a repeated entry reference and two unguarded entry references. Checked by reading both sides' messages; no command was run.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:146

Opportunity. The Build() side of each row asserted only the exception type, so DuplicateRegion and DoneInLambda could pass on a different builder rule. Fixed in a1066ae: each rejecting row now asserts a message fragment on the thrown exception, either its own BuilderMessage or the shared diagnostic fragment. DuplicateRegion expects "region 'r' is declared twice" and DoneInLambda expects "is configured by a lambda", and the fallback rules named in round 2 do not produce either text.

## Reviewer summary

Round 3 is clean: M3 and M4 are fixed, there are no new findings, and nothing is open.

I reviewed the fix delta since round 2 (commit a1066ae) at 669e88f2. Its only non-kanban change is the parity table test.

- **M3 (fixed):** 28 new rows cover every rule group round 2 listed, including all eleven calls forbidden on a submachine state. The table now has 76 rows. Both sides must reject 75 of them, and the enum alias is the one documented difference.
- **M4 (fixed):** every rejecting row now also checks the text of the `Build()` exception. `DuplicateRegion` and `DoneInLambda` can no longer pass on a different builder rule.

Two kinds of shared check still have no row, and I did not raise either as a finding:
- **Empty names:** these are argument guards in the builder and SM012 in the generator, not the SM023 rules the card names.
- **Submachine context type:** the generator checks this when it resolves machines against each other, outside the interpreter files the card lists. The parity table compiles without generated code, so it has no valid child machine to compare.

The goal restatement matches the card, so I recorded no misread. I ran no build, tests, audit or targeted command. The recorded results show the build passing with 0 errors, both parity and caching tests passing after this fix, and the audit with 0 failures. The 175 generator tests were recorded on the initial implementation only. No local run of the builder or Roslyn reader suites is recorded, so CI has to cover those.

I added the round 3 result and the clean disposition to `work.md` and left it unstaged.
