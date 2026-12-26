# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d76b3390689233162c95e72d9b7371c992ac85f5..1b668bd2b97d5c6835e60588cc156116036dba99
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-classes/csharp-names.cs:2

Opportunity. The source regions that state intent do not describe the new rule. Trigger (produced): this change. The Purpose of csharp-names.cs still says the file only checks that a model name can be a C# identifier, but it now also owns the member conflict rule. The CM007 text in the Design of definition-validator.cs:14-18 and generator-model-validator.cs:10-11 covers only distinct and inherited names. It does not mention a member named like its class, the reserved record names, `Violations` when the class has invariants, or duplicate literals. The CM007 descriptor title in class-model-diagnostics.cs:84 is still "Duplicate member or classifier". Impact: these regions are the intent evidence for later work, and task 067 will reconcile the two validators from them. Fix: extend the csharp-names.cs Purpose, add one or two sentences to the CM007 entry in both Design regions (name CSharpNames.MemberConflict as the shared rule), and widen the title, for example to "Duplicate or reserved name". Recurrence: none; this is judgment text.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-ramani-classes-tests/generator/class-model-generator.member-names.cs:12

Opportunity. Two new behaviors have no test. (1) Both validators add operation names to the conflict check with `.Concat(operations)` (generator-model-validator.cs:129, definition-validator.cs:160). The new tests use only attributes and one role, and no test in the repository declares an operation with a reserved name, so deleting that Concat in either validator should leave the tests green. (2) profile-interpreter.cs now reports ApplyProfile errors at the type argument, Apply errors at the argument and tag errors at the constructor argument. No test asserts a location on any profile diagnostic; the two location tests cover only an unrecognized call and an empty string argument. Trigger (produced): a later edit to either path, such as task 067, which reworks these member lists. Impact: the operation half of the rule, or the profile locations, can regress unnoticed. Fix: add an operation case (one named like its class and one reserved name) for both generator and runtime, and one multi-line Apply test with a non-constant tag that asserts the reported line. Recurrence: those tests.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes/definition-validator.cs:161

Violation, constructed. The conflict check also rejects names that would compile. `members` includes invariant names, but an invariant is emitted only as a string inside Violations(), never as a record member. An invariant named `Clone`, `Violations` or like its class is therefore rejected with a message about a record member conflict. An operation that is a legal overload, such as `ToString(string format)`, is rejected too. Trigger (constructed): a scan of the class-model files in the other org master checkouts found no invariant or operation with such a name. Impact: a false CM007 with an inaccurate message. Fix, if it is ever hit: check only attributes, roles and operations. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 066 at 1b668bd2b. I found no bugs. Two suggestions are open and one nit on a constructed trigger is recorded as wontfix, so the walk needs a small fix pass.

What the change does: `LocationInfo.From(SyntaxNode)` now starts a fluent call's span at the method name, and wrong arguments get their own span. Both validators report CM007 through a shared `CSharpNames.MemberConflict` for a member named like its class and for reserved record names. They also report duplicate enumeration literals. The local Door fixture is corrected. The implementation matches the restated goal and the card, and I found no misread.

Checks: I read the diff, both validators, the emitters, the interpreters, the Roslyn reader and the task 057 findings. I ran no build, test or audit, and relied on the recorded results (build with 0 errors, filtered tests 3/3, 18/18 and 15/15, audit with 0 failures). I ran a read-only text scan of 50 class-model files in the other org master checkouts. My first, wider version of that scan timed out and I stopped it. No timewarp-architecture model uses a name the new rule rejects.

Open: M1, the Purpose and Design text and the CM007 title do not describe the new rule. M2, the operation-name check and the new `Apply`/`ApplyProfile` locations have no test.

Follow-up outside this claim: the scan found 13 timewarp-dev-tools fixture models with the swapped roles. They will report CM007 when that repository takes the next Ramani version. I found no card for this in a quick search of its to-do column. Clashes with inherited members, including an inherited `Violations()`, are not covered here; task 067 already lists clashes with inherited members.

I added a Review section to `## Results` in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
