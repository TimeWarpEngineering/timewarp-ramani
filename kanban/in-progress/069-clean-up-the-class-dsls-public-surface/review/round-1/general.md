# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 87049c9be9b00178537783a5b7a2bfdd5593ff27..24d8fb3227c66de4ffacb09b042311a2c8b188c7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes/object-model-validator.cs:236

Violation, constructed. OM004 now rejects a correct value for an attribute typed with a nested System namespace. Trigger (constructed): an attribute of type "System.Net.IPAddress" with an IPAddress value. ModelTypes.Bare strips "System." and leaves "Net.IPAddress", which matches neither Type.Name ("IPAddress") nor Type.FullName ("System.Net.IPAddress"). Before this change the FullName comparison passed. Found by reading the code, not reproduced. A search of the org's master checkouts for Attribute("X", "System...") or its global:: form found no use. Impact: a valid object model fails to build. Fix: also compare FullName with the type after removing only "global::". Recurrence: a slot-conformance test with a nested System type. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-classes/object-model-validator.cs:236

Opportunity. The OM004 prefix change (RR-class-dsl-04, ticked on the card) has no test. No test in tests/timewarp-ramani-classes-tests gives a slot value to an attribute typed with a global::System. or System. prefix, and the Smoke and Expect lines in work.md do not mention it. Trigger (produced): this diff changes the comparison and every existing slot test still uses unprefixed types. Impact: removing or breaking the normalization fails nothing. Fix: add a case to objects/slot-conformance.cs where an attribute of type "global::System.DateOnly" accepts a DateOnly value and still reports OM004 for a wrong value. Recurrence: that test.

### M3 — Severity: suggestion — Status: open


Opportunity. The recorded results do not cover the generator part of the change. The only recorded test run is `--filter-tag Objects Conformance` (85 passed, 148 skipped by the filter). The tests tagged Generator, Profiles and Operations are listed only as "CI runs it". Trigger (produced): the interpreter argument lookup was rewritten across five files, and the new test ReorderedArgumentsAndPositionalFirstEnd_Should_MatchTheBuilder, the changed navigability and profiles tests, property-configure.cs and journal-entry-post.cs all fall outside that filter. Impact: work.md has no evidence that the largest part of the diff passes. Fix: run the class test project with the Generator, Profiles and Operations tags, or unfiltered, and record the command and counts under How to validate. Recurrence: record a run whose filter includes the tags of every changed test file.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-ramani-classes-generators-sources/interpreter/class-model-interpreter.cs:20

Opportunity, documentation drift. The Design region says Association, Aggregation, Composition and Generalization read Apply calls from "their configure lambda, the argument after the strings". documentation/class-model-profiles.md:52 likewise says they "take a configure lambda after their strings". With the seven-argument overloads deleted, that is true only for Generalization. For the other three, the argument after the strings is the first end's lambda. Trigger (produced): a reader follows either text and writes a positional seventh lambda with Apply(new Owned()). Impact: the stereotype goes to the first end, not the association, and CM013 rejects it when it does not extend Property. Fix: in both places say that Association, Aggregation and Composition take the relationship lambda as `configure:`, after the two end lambdas, and that Generalization takes it after its two strings. Recurrence: none beyond review; this is prose.

## Reviewer notes

Read the full diff against origin/master, plus the surrounding interpreter, builder, validator, materializer and Roslyn reader code, the changed tests, the documentation and the kitchen record.

Argument lookup: ClassModelSyntax.Argument resolves a named argument first and lets only an unnamed argument fill a position. I checked the parameter names it uses for associations, generalizations, attributes and operations against the builder signatures and found no mismatch. The third-argument choice in Attribute (multiplicity or configure) handles named, positional and unbound forms. A null configure argument is still ignored for attributes and associations.

Builders: StereotypeApplications keeps the completed checks and their messages. Every caller found in this repository that applies a stereotype to an association now uses configure:.

OM009: it is a warning, and BuildErrors filters by severity alone, so the class and object builders share one rule after the merge with master.

Unreachable shell check: InstanceReader.Reference tests IsBuildingShell before it calls Resolve, so removing the exception is sound, and the Design region says so.

Scope: the back-reference limit is stated in the validator Design and the glossary, as the card's first step asks. The restatement matches the task.

Concerns: the OM004 prefix change drops nested System namespaces (M1, constructed) and has no test (M2). The recorded test run leaves out the Generator, Profiles and Operations tags (M3). Two texts still describe the old position of the relationship lambda (M4).
