# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1b668bd2b97d5c6835e60588cc156116036dba99..a4b18155e6f066cf0aadad55981da7d67dbd4985
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-classes/csharp-names.cs:2

Opportunity. The source regions that state intent did not describe the new CM007 rule. Trigger (produced): this change. Impact: later work reads these regions as intent evidence. Fix: extend the Purpose, both Design regions and the descriptor title. Resolved in c26fefe: the csharp-names.cs Purpose covers member conflicts, both validator Design regions name CSharpNames.MemberConflict, the reserved names, Violations and duplicate literals, and the title is now "Duplicate or reserved name". Recurrence: none; this is judgment text.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-classes-tests/generator/class-model-generator.member-names.cs:28

Opportunity. The operation half of the name check and the profile diagnostic locations had no test. Trigger (produced): a later edit to either path, such as task 067. Impact: either could regress unnoticed. Fix: add operation cases for generator and runtime, and a multi-line Apply test that asserts the reported line. Resolved in c26fefe: ReservedOperation_Should_ReportCm007 covers Entry and Clone as operations on class Entry on both sides, and NonConstantTag_Should_ReportCm015 checks that the diagnostic starts on the line of Holder.TableName(). Recurrence: those tests.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes/definition-validator.cs:164

Violation, constructed. The conflict check also rejects names that would compile: an invariant named like a reserved member or its class, and a legal operation overload such as ToString(string format). Trigger (constructed): the round 1 scan of class-model files in the other org master checkouts found no such invariant or operation. Impact: a false CM007 with an inaccurate message. Fix, if it is ever hit: check only attributes, roles and operations, and allow legal overloads. Recurrence: a test with such an invariant. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 066 at a4b18155e. The fix pass resolves both open suggestions, I found no new issues, and nothing is open. The disposition is accepted-exceptions because M3 stays wontfix.

The delta since round 1 is 32 added and 3 removed lines in six product and test files. It changes comments, one diagnostic title and tests, with no change to validator logic.

M1 is fixed: the csharp-names.cs Purpose, both validator Design regions and the CM007 title now describe the shared name rule. M2 is fixed: operations named Entry and Clone on class Entry are tested in the generator and the runtime builder, and a multi-line Apply test checks the reported line of a non-constant tag. The ApplyProfile type-argument location still has no location test of its own. The round 1 fix did not ask for one, so I did not raise it.

I ran no build, test or audit. The recorded results cover the delta: build with 0 errors, filtered tests 4/4, 17/17, 18/18 and 15/15, and audit with 0 failures and 2 warnings. The restated goal matches the card, so there is no misread to record.

Follow-up outside this claim: 13 fixture models in timewarp-dev-tools still use the swapped roles and will report CM007 when that repository takes the next Ramani version. The branch was 14 commits behind master according to the offline context call.

I added the round 2 result, final counts and disposition to the Review section of work.md and left it unstaged.
