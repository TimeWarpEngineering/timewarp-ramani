# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5ffab84289e52ae6868a1fcff424ba7c4d9b1edf..a864bd54ddcd201fc63058f075232871d9c396e4
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:38

Opportunity. The parity table compared only 13 failing rules, and a row passed on any SM023 in its tree. Fixed in bc10ed7: 34 rows were added, and every rule round 1 listed now has a row. Each row asserts its own source file, the expected diagnostic id and a rule-specific message fragment. The Design region explains the SM007 row. Rules that round 1 did not list are tracked in M3.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note for ReadName was out of date and ReadConstantName had none. Fixed in bc10ed7: one note covers both helpers and says that `what` names the kind of name in the SM012 message.

### M3 — Severity: suggestion — Status: open

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:38

Opportunity. Round 1's list in M1 was incomplete: these rules are also enforced by both Build() and the generator and still have no parity row. (1) Duplicate vertex name: two pseudostates with one name, and a pseudostate named like a state (machine-interpreter.pseudostates.cs:139 and :178; state-machine-builder.cs AddPseudostate and AddState). (2) A choice or junction branch to an undeclared state. (3) An entry point that targets an undeclared state (machine-interpreter.cs:267). (4) The machine initial targeting a substate (machine-interpreter.cs:153). (5) Submachine state rules: a forbidden member such as Initial, Region, Defer, Invariant, Do, OnFault or OnViolation (RejectedOnSubmachine against ThrowIfSubmachine and ThrowIfSubmachineScope), a second reference to one entry point, and two unguarded entry references. (6) A missing initial on the machine, a composite or a named region (SM004). (7) A transition into another orthogonal region (SM011). (8) A completion or ViaExit transition with no target, and a violation row with a local, choice or junction target. Trigger (produced): someone changes one of these rules on one side only. Impact: the gap RR-machine-read-05 names stays open for them, and the card's Where list names .pseudostates.cs and .submachines.cs. Reading the submachine restriction lists on both sides showed no current disagreement. Fix: add a row for each group, one per forbidden submachine member kind; the table already supports other diagnostic ids. If a rule cannot fit the table, name it and the reason in the Design region. Recurrence: the completed table is the check. Found by reading; no command was run to test it.

### M4 — Severity: nit — Status: open

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:114

Opportunity. The Build() side of each row asserts only the exception type, so a row can pass on a different builder rule than its name says. Two rows do this today. DuplicateRegion configures the second region with `r => { }`; if the duplicate-name check in StateBuilder.Region were removed, CheckRegion would still throw InvalidOperationException because that region has no initial. DoneInLambda: if the IsConfiguredByLambda check in StateBuilder.Done were removed, state A would be added twice and AddState would throw InvalidOperationException. Trigger (produced): an edit that drops or breaks either builder rule. Impact: the table stays green while the two sides differ. Fix: add a builder message fragment to each row and assert it on the thrown exception, as the generator side already does; at minimum do so for these two rows. Recurrence: the fragment column is the check. Found by reading; no command was run.

## Reviewer notes

I reviewed the fix delta bc10ed7: the parity table test, the Design note in machine-interpreter.arguments.cs, and the updated Results in work.md. I read the generator's SM023 reports and the throw sites in the runtime builders, and compared both with the table rows. M1 and M2 are fixed as written. The 34 new rows cover every rule round 1 listed, and the id and message checks tie each generator error to its intended rule. The enum alias row remains the one documented exception. The rule comparison shows two remaining gaps. Some shared rules that round 1 did not list still have no row (M3). The Build() side checks only the exception type, which hides two rows from builder drift (M4). The fix delta changes no product behavior, only a comment and a test. The recorded results cover the changed tests: both MachineRules_Given_ tests passed after the fix. No gate was run in this review.
