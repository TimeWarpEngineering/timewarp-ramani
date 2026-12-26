# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5ffab84289e52ae6868a1fcff424ba7c4d9b1edf..a864bd54ddcd201fc63058f075232871d9c396e4
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:38

Opportunity. The parity table compared only 13 failing rules, and a row passed on any SM023 in its tree. Fixed in bc10ed7: 34 rows were added, and every rule round 1 listed now has a row. Each row asserts its own source file, the expected diagnostic id and a rule-specific message fragment. The Design region explains the SM007 row. Rules that round 1 did not list are tracked in M3.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note for ReadName was out of date and ReadConstantName had none. Fixed in bc10ed7: one note covers both helpers and says that `what` names the kind of name in the SM012 message.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:38

Opportunity. Round 1's list in M1 was incomplete: these rules are also enforced by both Build() and the generator and still have no parity row. (1) Duplicate vertex name: two pseudostates with one name, and a pseudostate named like a state (machine-interpreter.pseudostates.cs:139 and :178; state-machine-builder.cs AddPseudostate and AddState). (2) A choice or junction branch to an undeclared state. (3) An entry point that targets an undeclared state (machine-interpreter.cs:267). (4) The machine initial targeting a substate (machine-interpreter.cs:153). (5) Submachine state rules: a forbidden member such as Initial, Region, Defer, Invariant, Do, OnFault or OnViolation (RejectedOnSubmachine against ThrowIfSubmachine and ThrowIfSubmachineScope), a second reference to one entry point, and two unguarded entry references. (6) A missing initial on the machine, a composite or a named region (SM004). (7) A transition into another orthogonal region (SM011). (8) A completion or ViaExit transition with no target, and a violation row with a local, choice or junction target. Trigger (produced): someone changes one of these rules on one side only. Impact: the gap RR-machine-read-05 names stays open for them, and the card's Where list names .pseudostates.cs and .submachines.cs. Reading the submachine restriction lists on both sides showed no current disagreement. Fix: add a row for each group, one per forbidden submachine member kind; the table already supports other diagnostic ids. If a rule cannot fit the table, name it and the reason in the Design region. Recurrence: the completed table is the check. Found by reading; no command was run to test it.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:114

Opportunity. The Build() side of each row asserts only the exception type, so a row can pass on a different builder rule than its name says. Two rows do this today. DuplicateRegion configures the second region with `r => { }`; if the duplicate-name check in StateBuilder.Region were removed, CheckRegion would still throw InvalidOperationException because that region has no initial. DoneInLambda: if the IsConfiguredByLambda check in StateBuilder.Done were removed, state A would be added twice and AddState would throw InvalidOperationException. Trigger (produced): an edit that drops or breaks either builder rule. Impact: the table stays green while the two sides differ. Fix: add a builder message fragment to each row and assert it on the thrown exception, as the generator side already does; at minimum do so for these two rows. Recurrence: the fragment column is the check. Found by reading; no command was run.

## Reviewer summary

I reviewed the round 2 fix delta (commit bc10ed7) at a864bd54 against the round 1 findings, the card and the goal restatement. The fix pass resolved M1 and M2. I raised two new findings, both in the parity table test, so one more small fix pass is needed. I found no product code bug.

- **M1 (fixed):** the table now has 48 rows, and every rule round 1 listed has one. Each row checks its own source file, the expected diagnostic id and a message fragment that names the rule. SM007 covers history on a leaf state, and the Design region explains that choice.
- **M2 (fixed):** the Design note now covers both `ReadName` and `ReadConstantName`.
- **M3 (new suggestion):** round 1's list was incomplete. Several rules that both `Build()` and the generator enforce still have no row. They include duplicate vertex names, most of the submachine state rules, an undeclared branch or entry point target, and a missing initial. The card names the files that hold many of them. I compared the submachine restriction lists on both sides by reading and found no current disagreement.
- **M4 (new nit):** the `Build()` side of each row checks only the exception type. Two rows, `DuplicateRegion` and `DoneInLambda`, would stay green if their `Build()` rule were deleted, because a different rule throws the same type.

The restatement matches the card, so I recorded no misread. I ran no build, tests, audit or targeted command. The recorded results show the build passing with 0 errors, 175 generator tests passing, both parity and caching tests passing after the fix, and the audit with 0 failures. I added a round 2 note to `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M3, M4
