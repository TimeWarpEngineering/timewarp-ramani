# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 95540e046f2175e877e3d56094040a930ae1d54b..78e89ccd457f734bb92679d896db424a62ee4133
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
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/class-model-profiles.md:84

Opportunity (documentation drift). The change adds the public error CM019, but no document names it. Trigger (produced): an author gets CM019 and looks it up. The profile Diagnostics table ends at CM017, the Constraints bullet at line 34 does not say what happens when the method is not public static, and readme.md:6 describes the page as covering CM013 to CM017. Impact: a build-breaking rule is undocumented, and it is the only profile rule missing from the table. Fix: add a CM019 row (Error, Generator, a [StereotypeConstraint] method is not public static), add a short clause to the Constraints bullet, and update the range in readme.md:6. Recurrence: a test that compares the CM ids in ClassModelDiagnostics with the documented ids would catch this; it is not needed for this fix.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-classes/class-builder.cs:5

Opportunity. Design text beside the changed code was not updated. (a) The ClassBuilder Design region explains what happens to an attribute or invariant that never reaches the class. It does not say that an operation opened without Done() now throws CM010 when the class completes or another nested operation starts. The original review of RR-class-dsl-01 pointed out that this region omits operations. (b) source/timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj:33 names csharp-names.cs and model-types.cs as the linked runtime files and omits class-members.cs. (c) The ClassHierarchy Design region has an entry for its other lookups but none for the new Members(). Trigger (produced): the next reader of these files. Impact: the recorded intent is incomplete for the rule this task adds. Fix: add one sentence or entry in each of the three places. Recurrence: none needed beyond review.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes/class-hierarchy.cs:47

Violation, constructed. Build() and the generator can still report different rule ids when a general is not a declared class. ClassHierarchy adds every generalization to Parents, while GeneratorModelValidator keeps only those between declared classes. The deleted CheckInheritedMembers had the same filter. Trigger (constructed): Child has an attribute Name, Generalization("Child", "Unknown"), and an association gives the undeclared Unknown a role called Name. Build() then throws CM007 (redeclares a name inherited from 'Unknown') before it reaches CM005, while the generator reports only CM005. An inherited composition on Unknown similarly adds a runtime-only CM002. Impact: both sides still reject the model, but the runtime message points at the wrong cause. Fix: in the ClassHierarchy constructor, add a parent only when both names are in Classes. Recurrence: one more row in the parity table. Established by reading the code; no command was run. Wontfix rationale: constructed trigger, no org model has this setup, recorded once and does not block.

## Reviewer summary

Round 1 review of task 067 at 78e89cc. The code does what the card asks, and I found no blocking correctness defect. Two small documentation and Design-region findings are open and need a fix pass. One constructed parity gap is recorded as wontfix.

What I confirmed by reading the code:
- An operation without Done() is now CM010 in both ClassBuilder and the generator.
- CM002 counts compositions over the class and its generals on both sides.
- CM007 and CM008 come from one shared ClassMembers file, which is also in the shipped reader source list.
- CM019 reports [StereotypeConstraint] methods that are not public static, in the generator only.
- A table of 15 bad models runs the same expression through both sides.

The goal restatement matches the task, so no misread was recorded. The only [StereotypeConstraint] methods I found in other org repos (timewarp-architecture and timewarp-dev-tools-app) are public static, so CM019 does not break them.

I ran no build, test, audit or targeted command. I relied on the recorded Results: the build passed, 115 Generator and Conformance tests passed, and the audit passed. The recorded test run left 111 tests outside its filter, so the host gate and CI have to cover those.

Remaining limits:
- The parity table compares the generator's rule ids with the first error Build() throws, not with every runtime diagnostic.
- Apart from the member rules, most rules still exist twice. The card allows that as the smaller first step.

## Reviewer detail

fix pass needed for open findings M1, M2
