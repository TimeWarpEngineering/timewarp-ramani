# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ad00600da1875ab8a3a23b550dae484c860256e..d0f90c447bc1fc4183a0c82159a0b4f8d610cac1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/trace-coverage.cs:148

Violation. Transitions that target an exit point counted, and no standalone trace could close them. Fixed: Index still gives each exit row its ordinal and its Rows entry, but leaves it out of Items, so later rows of the same state keep matching the generated identities. The Design region and the guide state the same rule for entry and exit points. StandaloneTraces_Should_CoverAllRowsExceptEntryAndExitPoints runs InnerLogMachine to a complete report with 4 declared rows, including SubFinish and SubPing, which are declared after exit rows.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/coverage/trace-coverage.cs:175

Opportunity. Paths the change added or fixed had no coverage test. Fixed with three tests: FirstHistoryEntry_Should_CreditTheDefaultRow (NestLogMachine enters history with nothing remembered), ActivityEndingBeforeRegionFinal_Should_NotBeUnmatched (CompositeDoMachine) and ChildRefusal_Should_NotBeUnmatchedInTheHost (RsHostMachine, which also checks that the reason came from the child).

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/trace-coverage.md:37

Opportunity (documentation drift). Four places still described the deleted search or the old MachineStep members. Fixed: both guide table rows, the readme line and the MachineStep Design region now match the code, including that record equality compares the arrays by reference.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/trace-coverage.credit.cs:77

Opportunity (deletion). AddStep kept a list parameter although only one list was left. Fixed: it is now AddUnmatched and writes to Unmatched directly. Both callers are updated, and no reference to AddStep remains.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani/trace-coverage.cs:89

Violation, constructed. A refusal declared on a submachine state can never be credited, because Record skips every refusal while a submachine is active. Trigger (constructed): a host that declares .Refuse or .RefuseOthers on its submachine state; no machine found in this repository declares one. Impact: that refusal stays 'not exercised' in every report. Fix if it is ever needed: have the generated step say whether the child or the host refused. Recurrence: a coverage test with a refusing host. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 reviewed the fix delta since round 1, at d0f90c4. M1 to M4 are fixed, and I found nothing new. The exception recorded in round 1, M5, stays as wontfix, so the disposition is accepted-exceptions.

- **M1 (the blocker):** rows that leave through an exit point no longer count towards coverage. They still hold their place in the row numbering, so later rows of the same state are credited correctly. A new test runs a standalone machine with exit points to a complete report: four rows and no gaps.
- **M2:** there are now tests for the history default row, an activity that ends before its region does, and a refusal by a child machine.
- **M3:** the guide, the readme and the MachineStep Design region now describe what the code does.
- **M4:** the leftover list parameter is gone.

I ran no build, tests or audit; this review is from reading the code and the recorded results. Those results list a passing build, 25 passing trace coverage tests and a clean audit for this fix pass. CI runs the full test project. The branch was 5 commits behind master when I started.

I updated the review disposition in work.md and left it unstaged for the host.
