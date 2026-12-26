# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a864bd54ddcd201fc63058f075232871d9c396e4..669e88f2d12e9c7b82b33f9b133c9c649dbd236c
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:40

Opportunity. The parity table compared only 13 failing rules, and a row passed on any SM023 in its tree. Fixed in bc10ed7: 34 rows were added for the rules round 1 listed, and each row asserts its own source file, the expected diagnostic id and a rule-specific message fragment. The rows are still present and unweakened after fix pass 3.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note for ReadName was out of date and ReadConstantName had none. Fixed in bc10ed7: one note covers both helpers and says that `what` names the kind of name in the SM012 message. Fix pass 3 did not touch this file.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:89

Opportunity. Rules enforced by both Build() and the generator that round 1 did not list had no parity row. Fixed in a1066ae: 28 rows (lines 89-116) cover each group round 2 listed: duplicate vertex names, undeclared choice, junction and entry point targets, a machine initial on a substate, missing initials (SM004), a transition into another orthogonal region (SM011), completion and ViaExit transitions with no target, local, choice and junction violation targets, all eleven calls RejectedOnSubmachine names, a repeated entry reference and two unguarded entry references. Checked by reading both sides' messages; no command was run.

### M4 — Severity: nit — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:146

Opportunity. The Build() side of each row asserted only the exception type, so DuplicateRegion and DoneInLambda could pass on a different builder rule. Fixed in a1066ae: each rejecting row now asserts a message fragment on the thrown exception, either its own BuilderMessage or the shared diagnostic fragment. DuplicateRegion expects "region 'r' is declared twice" and DoneInLambda expects "is configured by a lambda", and the fallback rules named in round 2 do not produce either text.

## Reviewer notes

Reviewed the delta a864bd54..669e88f2 against M3, M4, the card and the goal restatement. The only non-kanban change is ramani-generator.machine-rules.cs. I compared the new rows with the throw sites in the state machine, state, region, pseudostate, transition, completion and exit builders, and with the interpreter's diagnostic messages. Every group in M3 has a row, and the eleven forbidden submachine calls match RejectedOnSubmachine and the builder's ThrowIfSubmachine and ThrowIfSubmachineScope calls. The new builder message assertion makes each rejecting row depend on the text of its rule, which resolves M4. The existing chains, ids and generator fragments are unchanged, so no check was weakened. The three violation-target rows share one builder fragment, but if one target kind were dropped from the rule, its undeclared target would produce a different message and the row would fail. Two kinds of shared check have no row and are not findings: empty names, which are argument guards and SM012, and the submachine context type, which the generator checks during cross-machine resolution and this table cannot exercise without generated code. Recorded results cover the fix: both tests in the class passed after it. No build, test, audit or targeted command was run. Conclusion: clean, with no open findings.
