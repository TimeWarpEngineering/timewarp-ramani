# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 87049c9be9b00178537783a5b7a2bfdd5593ff27..24d8fb3227c66de4ffacb09b042311a2c8b188c7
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
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes/object-model-validator.cs:236

Violation, constructed. OM004 now rejects a correct value for an attribute typed with a nested System namespace. Trigger (constructed): an attribute of type "System.Net.IPAddress" with an IPAddress value. ModelTypes.Bare strips "System." and leaves "Net.IPAddress", which matches neither Type.Name ("IPAddress") nor Type.FullName ("System.Net.IPAddress"). Before this change the FullName comparison passed. Found by reading the code, not reproduced. A search of the org's master checkouts for Attribute("X", "System...") or its global:: form found no use. Impact: a valid object model fails to build. Fix: also compare FullName with the type after removing only "global::". Recurrence: a slot-conformance test with a nested System type. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-classes/object-model-validator.cs:236

Opportunity. The OM004 prefix change (RR-class-dsl-04, ticked on the card) has no test. No test in tests/timewarp-ramani-classes-tests gives a slot value to an attribute typed with a global::System. or System. prefix, and the Smoke and Expect lines in work.md do not mention it. Trigger (produced): this diff changes the comparison and every existing slot test still uses unprefixed types. Impact: removing or breaking the normalization fails nothing. Fix: add a case to objects/slot-conformance.cs where an attribute of type "global::System.DateOnly" accepts a DateOnly value and still reports OM004 for a wrong value. Recurrence: that test.

### M3 — Severity: suggestion — Status: open

- Axis: general

Opportunity. The recorded results do not cover the generator part of the change. The only recorded test run is `--filter-tag Objects Conformance` (85 passed, 148 skipped by the filter). The tests tagged Generator, Profiles and Operations are listed only as "CI runs it". Trigger (produced): the interpreter argument lookup was rewritten across five files, and the new test ReorderedArgumentsAndPositionalFirstEnd_Should_MatchTheBuilder, the changed navigability and profiles tests, property-configure.cs and journal-entry-post.cs all fall outside that filter. Impact: work.md has no evidence that the largest part of the diff passes. Fix: run the class test project with the Generator, Profiles and Operations tags, or unfiltered, and record the command and counts under How to validate. Recurrence: record a run whose filter includes the tags of every changed test file.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-classes-generators-sources/interpreter/class-model-interpreter.cs:20

Opportunity, documentation drift. The Design region says Association, Aggregation, Composition and Generalization read Apply calls from "their configure lambda, the argument after the strings". documentation/class-model-profiles.md:52 likewise says they "take a configure lambda after their strings". With the seven-argument overloads deleted, that is true only for Generalization. For the other three, the argument after the strings is the first end's lambda. Trigger (produced): a reader follows either text and writes a positional seventh lambda with Apply(new Owned()). Impact: the stereotype goes to the first end, not the association, and CM013 rejects it when it does not extend Property. Fix: in both places say that Association, Aggregation and Composition take the relationship lambda as `configure:`, after the two end lambdas, and that Generalization takes it after its two strings. Recurrence: none beyond review; this is prose.

## Reviewer summary

Round 1 review of task 069 at 24d8fb322. The change does what the card asks, and I found no misread between the goal restatement and the task. The six old association overloads and the seven-argument rule are gone. The generator looks arguments up by name first, then by position. OM009 is a warning, with no special case left in BuildErrors. The repeated Apply code now lives in StereotypeApplications and StereotypeBuilder. The unused members are deleted and both validators are internal.

Three findings are open:
- M2: no test covers the OM004 prefix change.
- M3: the kitchen record shows no passing run of the Generator, Profiles and Operations tests. Those cover the largest part of the diff, including the one new test.
- M4: one Design region and one documentation line still say the relationship configure lambda follows the strings. A lambda in that position now configures the first end.

One finding is recorded as wontfix. M1: stripping the prefix makes OM004 reject a correct value for a type in a nested System namespace, such as System.Net.IPAddress, which passed before this change. A search of the org's master checkouts found no model attribute typed that way, so the trigger is constructed.

I ran no build, test, audit or hook. M1 comes from reading the code and was not reproduced. I updated only the kitchen's work.md (session line and review status) and left it unstaged.

## Reviewer detail

fix pass needed for open findings M2, M3, M4
