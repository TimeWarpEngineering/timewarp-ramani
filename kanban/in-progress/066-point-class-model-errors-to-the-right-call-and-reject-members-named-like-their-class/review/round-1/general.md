# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d76b3390689233162c95e72d9b7371c992ac85f5..1b668bd2b97d5c6835e60588cc156116036dba99
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-classes/csharp-names.cs:2

Opportunity. The source regions that state intent do not describe the new rule. Trigger (produced): this change. The Purpose of csharp-names.cs still says the file only checks that a model name can be a C# identifier, but it now also owns the member conflict rule. The CM007 text in the Design of definition-validator.cs:14-18 and generator-model-validator.cs:10-11 covers only distinct and inherited names. It does not mention a member named like its class, the reserved record names, `Violations` when the class has invariants, or duplicate literals. The CM007 descriptor title in class-model-diagnostics.cs:84 is still "Duplicate member or classifier". Impact: these regions are the intent evidence for later work, and task 067 will reconcile the two validators from them. Fix: extend the csharp-names.cs Purpose, add one or two sentences to the CM007 entry in both Design regions (name CSharpNames.MemberConflict as the shared rule), and widen the title, for example to "Duplicate or reserved name". Recurrence: none; this is judgment text.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-ramani-classes-tests/generator/class-model-generator.member-names.cs:12

Opportunity. Two new behaviors have no test. (1) Both validators add operation names to the conflict check with `.Concat(operations)` (generator-model-validator.cs:129, definition-validator.cs:160). The new tests use only attributes and one role, and no test in the repository declares an operation with a reserved name, so deleting that Concat in either validator should leave the tests green. (2) profile-interpreter.cs now reports ApplyProfile errors at the type argument, Apply errors at the argument and tag errors at the constructor argument. No test asserts a location on any profile diagnostic; the two location tests cover only an unrecognized call and an empty string argument. Trigger (produced): a later edit to either path, such as task 067, which reworks these member lists. Impact: the operation half of the rule, or the profile locations, can regress unnoticed. Fix: add an operation case (one named like its class and one reserved name) for both generator and runtime, and one multi-line Apply test with a non-constant tag that asserts the reported line. Recurrence: those tests.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes/definition-validator.cs:161

Violation, constructed. The conflict check also rejects names that would compile. `members` includes invariant names, but an invariant is emitted only as a string inside Violations(), never as a record member. An invariant named `Clone`, `Violations` or like its class is therefore rejected with a message about a record member conflict. An operation that is a legal overload, such as `ToString(string format)`, is rejected too. Trigger (constructed): a scan of the class-model files in the other org master checkouts found no invariant or operation with such a name. Impact: a false CM007 with an inaccurate message. Fix, if it is ever hit: check only attributes, roles and operations. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the whole diff against the card, the restated goal and the task 057 findings RR-class-generator-01 and -02.

Locations: From(SyntaxNode) trims an invocation to start at the method name and end at the call's end, which gives the start position the card asks for. Every caller that reports a call goes through it. Callers that report an argument mostly pass a Location or an ArgumentSyntax, so an argument that is itself a call is not trimmed. The two that still pass the expression node (class-model-syntax.cs:36 and class-model-interpreter.relationships.cs:61) would start at the inner method name, which still marks the wrong argument. The model location now starts at Named, which suits the rules reported there. Removing the locationInfo parameter is a clean deletion.

Names: the reserved list matches what the emitted records cannot declare, and Violations is reserved only when the class itself emits that method. The rule is one shared source file used by both validators. The runtime Error helper adds the CM007 prefix. The duplicate literal check closes the generator gap; at run time the builder already throws, now with the id. Members named like an inherited feature remain with task 067.

Consumers: the Roslyn reader replays the model through the runtime builder and stays consistent. No timewarp-architecture model in the scan is affected. The 13 timewarp-dev-tools fixtures are outside this claim and need correcting on the next version bump.

Tests and record: the Done-when is met. Each reserved name is tested as an attribute on both sides, and two tests check a reported line. The recorded results cover the changed classes. No check was silenced or weakened; the ToString test input was split over two lines so that it can assert the line.

Conclusion: no bugs. Two small suggestions are open: M1 for stale intent text and M2 for untested operation and profile paths. M3 is a constructed nit, recorded as wontfix.
