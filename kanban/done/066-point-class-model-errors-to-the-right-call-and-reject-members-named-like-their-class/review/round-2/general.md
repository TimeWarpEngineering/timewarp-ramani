# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1b668bd2b97d5c6835e60588cc156116036dba99..a4b18155e6f066cf0aadad55981da7d67dbd4985
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-classes/csharp-names.cs:2

Opportunity. The source regions that state intent did not describe the new CM007 rule. Trigger (produced): this change. Impact: later work reads these regions as intent evidence. Fix: extend the Purpose, both Design regions and the descriptor title. Resolved in c26fefe: the csharp-names.cs Purpose covers member conflicts, both validator Design regions name CSharpNames.MemberConflict, the reserved names, Violations and duplicate literals, and the title is now "Duplicate or reserved name". Recurrence: none; this is judgment text.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-classes-tests/generator/class-model-generator.member-names.cs:28

Opportunity. The operation half of the name check and the profile diagnostic locations had no test. Trigger (produced): a later edit to either path, such as task 067. Impact: either could regress unnoticed. Fix: add operation cases for generator and runtime, and a multi-line Apply test that asserts the reported line. Resolved in c26fefe: ReservedOperation_Should_ReportCm007 covers Entry and Clone as operations on class Entry on both sides, and NonConstantTag_Should_ReportCm015 checks that the diagnostic starts on the line of Holder.TableName(). Recurrence: those tests.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes/definition-validator.cs:164

Violation, constructed. The conflict check also rejects names that would compile: an invariant named like a reserved member or its class, and a legal operation overload such as ToString(string format). Trigger (constructed): the round 1 scan of class-model files in the other org master checkouts found no such invariant or operation. Impact: a false CM007 with an inaccurate message. Fix, if it is ever hit: check only attributes, roles and operations, and allow legal overloads. Recurrence: a test with such an invariant. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the product and test delta from 1b668bd2b to a4b18155e, the updated Results record, and the code the delta describes.

Intent text: the new Design sentences match the code in both validators. MemberConflict is called for attributes, roles, invariants and operations, Violations is reserved only when the class has invariants, and duplicate literals are rejected on both sides. The wider CM007 title fits every use of the descriptor, and no other source, test or document quotes the old title.

Tests: the operation test uses a class with only an operation, so the CM007 it expects can come only from the operation names in the conflict check. The generator helper requires CM007 as the only diagnostic and no generated source. The profile test puts the Apply call, the constructor and the argument on three lines, so a location at the call or the constructor would fail it. Its input was reformatted to allow that, and its earlier message assertion is kept, so no check was weakened.

Record: the Results section lists a new build, the added profile test class, the new test count and a new audit. It covers the delta.

Conclusion: M1 and M2 are fixed, M3 stays wontfix as a constructed nit, and there are no new findings.
