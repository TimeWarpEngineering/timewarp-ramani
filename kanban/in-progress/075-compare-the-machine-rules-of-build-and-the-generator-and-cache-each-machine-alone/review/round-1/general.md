# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 61353dc0d2d832a27f92bb0e6497a9bb4a2f6de0..5ffab84289e52ae6868a1fcff424ba7c4d9b1edf
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:37

Opportunity. The parity table compares only 13 failing rules, so most rules written in both Build() and the interpreter are still compared by nothing, which is the gap RR-machine-read-05 names. Trigger (produced): someone changes or adds a rule on one side only. These rules exist on both sides and have no row: second initial (top, composite, named region); duplicate region name; second history; named regions mixed with own substates, initial or history; initial on a state with no substates; default history target outside the composite; .On without .Done(); .Done() on a lambda-configured state; second guard, effect, entry, exit or doActivity; second Else on a choice; duplicate Refuse, RefuseOthers or Defer, and Refuse with Defer; duplicate invariant name; the special rows (.On<DoActivityFaulted>, .OnFault().Else(), violation or fault with .ExitVia, .On<InvariantViolated>().Internal()); .ViaEntry or .ViaExit on a state that is not a submachine state. The task 057 evidence for RR-machine-read-04 names this shared test as the guard for the InvariantViolated drift, and that row is missing too. Each row also accepts any SM023 in its tree, so a row can pass for a different rule than its name says. Impact: SM023's promise that the author sees at compile time what Build() would throw is checked for only a minority of the rules. Fix: add a row for each rule above that both sides enforce. Give each row the expected diagnostic id, since some rules report another id (history outside a composite uses its own descriptor), and a short message fragment for the generator side. If a rule cannot fit the table, say so in the test's Design region. Recurrence: the completed table is the check. Found by reading both sides; no command was run.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note is out of date after this change. It says 'ReadName: A pseudostate name: a compile-time constant string', but ReadName now takes a `what` argument and also reads exit point names for .ExitVia. ReadConstantName, which moved into this file and also serves region, connection point, entry point and exit point names, has no note. Trigger (produced): a reader uses the Design region to see which names these helpers cover. Impact: the region describes the earlier code. Fix: reword the note to cover both helpers, for example 'ReadName, ReadConstantName: a non-empty compile-time constant string; `what` names the kind of name in the SM012 message'. Recurrence: none beyond review; this is prose.

## Reviewer notes

I read the full product diff, the submachine resolver, the three shared model files, the project files and shared-reader.props, both rule sets (the runtime builders and the interpreter), the existing generator tests by search, and the task 057 and 074 records.

Correctness: the SelectMany change keeps cross-machine resolution on the collected set and compares each MachineResult by value. Diagnostics still resolve against the current compilation, so pragma and editorconfig severity still apply. The caching test filters output steps by the MachineResult input, so it measures source emission and not the compilation-dependent diagnostics output.

Shared source: the deleted machine copies had the same logic as the class-model copies apart from a null check and the visibility of AsArray. The Roslyn package gets the models only through shared-reader.props, and connection-point-names.cs is included once in each project that needs it.

Helper consolidation keeps behavior, apart from corrected message wording for region names, exit point names and the missing-target list. The last two were named as drift in the original evidence.

The gap is the parity check. The table is sound for the rules it lists, but it leaves out most of the rules that exist on both sides and does not check which rule fired (M1). One Design note is out of date (M2).

The recorded validation covers the build, the generator tests and the audit. The builder and Roslyn reader suites are left to CI. I did not raise that as a finding, because the build compiles the reader and the parity table exercises the moved connection point check at run time.
