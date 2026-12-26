# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 61353dc0d2d832a27f92bb0e6497a9bb4a2f6de0..5ffab84289e52ae6868a1fcff424ba7c4d9b1edf
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.machine-rules.cs:37

Opportunity. The parity table compares only 13 failing rules, so most rules written in both Build() and the interpreter are still compared by nothing, which is the gap RR-machine-read-05 names. Trigger (produced): someone changes or adds a rule on one side only. These rules exist on both sides and have no row: second initial (top, composite, named region); duplicate region name; second history; named regions mixed with own substates, initial or history; initial on a state with no substates; default history target outside the composite; .On without .Done(); .Done() on a lambda-configured state; second guard, effect, entry, exit or doActivity; second Else on a choice; duplicate Refuse, RefuseOthers or Defer, and Refuse with Defer; duplicate invariant name; the special rows (.On<DoActivityFaulted>, .OnFault().Else(), violation or fault with .ExitVia, .On<InvariantViolated>().Internal()); .ViaEntry or .ViaExit on a state that is not a submachine state. The task 057 evidence for RR-machine-read-04 names this shared test as the guard for the InvariantViolated drift, and that row is missing too. Each row also accepts any SM023 in its tree, so a row can pass for a different rule than its name says. Impact: SM023's promise that the author sees at compile time what Build() would throw is checked for only a minority of the rules. Fix: add a row for each rule above that both sides enforce. Give each row the expected diagnostic id, since some rules report another id (history outside a composite uses its own descriptor), and a short message fragment for the generator side. If a rule cannot fit the table, say so in the test's Design region. Recurrence: the completed table is the check. Found by reading both sides; no command was run.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.arguments.cs:24

Opportunity. The Design note is out of date after this change. It says 'ReadName: A pseudostate name: a compile-time constant string', but ReadName now takes a `what` argument and also reads exit point names for .ExitVia. ReadConstantName, which moved into this file and also serves region, connection point, entry point and exit point names, has no note. Trigger (produced): a reader uses the Design region to see which names these helpers cover. Impact: the region describes the earlier code. Fix: reword the note to cover both helpers, for example 'ReadName, ReadConstantName: a non-empty compile-time constant string; `what` names the kind of name in the SM012 message'. Recurrence: none beyond review; this is prose.

## Reviewer summary

I reviewed the task 075 product diff at 5ffab842 against the card, the goal restatement and the original review evidence from task 057. I found no correctness bug, but two findings are open and need a fix pass.

- Caching (RR-machine-read-06): done as asked. Submachines are still resolved together, then `SelectMany` lets each `MachineResult` be cached alone. The new test checks that the edited machine is Modified and the other is Cached.
- Shared code (RR-machine-read-07): the three model files now exist once. The Roslyn package takes them only through `shared-reader.props`, so nothing is compiled twice. The repeated trigger, unwrap, constant-name and connection-point helpers are each down to one copy. The `.ExitVia` wording drift named in the original evidence is also fixed.
- Rule comparison (RR-machine-read-05): only partly done.
  - M1 (suggestion): the parity table exercises 13 failing rules. Whole groups of rules that both sides enforce have no row, and a row passes on any SM023 error rather than the intended one.
  - M2 (nit): the `ReadName` Design note is out of date.

The restatement matches the card, so I recorded no misread. I ran no build, tests, audit or targeted command. The recorded results show the build passing with 0 errors, 175 generator tests passing and the audit with 0 failures. The builder and Roslyn reader test suites were not recorded as run locally, so CI has to cover them. I added a short round 1 note to `work.md`.

## Reviewer detail

fix pass needed for open findings M1, M2
