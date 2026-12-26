# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ad00600da1875ab8a3a23b550dae484c860256e..d0f90c447bc1fc4183a0c82159a0b4f8d610cac1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani/trace-coverage.cs:148

Violation. Transitions that target an exit point counted, and no standalone trace could close them. Fixed: Index still gives each exit row its ordinal and its Rows entry, but leaves it out of Items, so later rows of the same state keep matching the generated identities. The Design region and the guide state the same rule for entry and exit points. StandaloneTraces_Should_CoverAllRowsExceptEntryAndExitPoints runs InnerLogMachine to a complete report with 4 declared rows, including SubFinish and SubPing, which are declared after exit rows.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/coverage/trace-coverage.cs:175

Opportunity. Paths the change added or fixed had no coverage test. Fixed with three tests: FirstHistoryEntry_Should_CreditTheDefaultRow (NestLogMachine enters history with nothing remembered), ActivityEndingBeforeRegionFinal_Should_NotBeUnmatched (CompositeDoMachine) and ChildRefusal_Should_NotBeUnmatchedInTheHost (RsHostMachine, which also checks that the reason came from the child).

### M3 — Severity: nit — Status: fixed

- Location: documentation/trace-coverage.md:37

Opportunity (documentation drift). Four places still described the deleted search or the old MachineStep members. Fixed: both guide table rows, the readme line and the MachineStep Design region now match the code, including that record equality compares the arrays by reference.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani/trace-coverage.credit.cs:77

Opportunity (deletion). AddStep kept a list parameter although only one list was left. Fixed: it is now AddUnmatched and writes to Unmatched directly. Both callers are updated, and no reference to AddStep remains.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani/trace-coverage.cs:89

Violation, constructed. A refusal declared on a submachine state can never be credited, because Record skips every refusal while a submachine is active. Trigger (constructed): a host that declares .Refuse or .RefuseOthers on its submachine state; no machine found in this repository declares one. Impact: that refusal stays 'not exercised' in every report. Fix if it is ever needed: have the generated step say whether the child or the host refused. Recurrence: a coverage test with a refusing host. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta from 0ad0060 to d0f90c4: the coverage index, the unmatched-step helper, the MachineStep Design region, the guide, the readme and the new tests. Also read the fixture machines those tests use and the generator's exit point guard.

The counting rule is right. Exit rows keep their ordinal and their identity entry, so rows declared after them still match the generated identities, and they no longer appear as declared transitions. The host's own exit bindings start at a connection point reference and target a normal state, so they still count.

Each new test reaches the path it names. The InnerLogMachine test fires all four remaining rows. The history test restores outside the composite, so nothing is remembered and the default row fires. The activity test ends the activity while its region is still in BoxA. The refusal test checks that the reason came from the child.

The wording now matches the code. The recorded results for this fix pass cover the build, the 25 trace coverage tests and the audit. No gates or targeted commands were run for this review. The implementer's restatement matches the task, so there is no misread to record. M1 to M4 are fixed, M5 stays wontfix as a constructed trigger, and there are no new findings.
