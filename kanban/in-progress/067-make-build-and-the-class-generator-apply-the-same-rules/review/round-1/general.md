# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 95540e046f2175e877e3d56094040a930ae1d54b..78e89ccd457f734bb92679d896db424a62ee4133
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/class-model-profiles.md:84

Opportunity (documentation drift). The change adds the public error CM019, but no document names it. Trigger (produced): an author gets CM019 and looks it up. The profile Diagnostics table ends at CM017, the Constraints bullet at line 34 does not say what happens when the method is not public static, and readme.md:6 describes the page as covering CM013 to CM017. Impact: a build-breaking rule is undocumented, and it is the only profile rule missing from the table. Fix: add a CM019 row (Error, Generator, a [StereotypeConstraint] method is not public static), add a short clause to the Constraints bullet, and update the range in readme.md:6. Recurrence: a test that compares the CM ids in ClassModelDiagnostics with the documented ids would catch this; it is not needed for this fix.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-ramani-classes/class-builder.cs:5

Opportunity. Design text beside the changed code was not updated. (a) The ClassBuilder Design region explains what happens to an attribute or invariant that never reaches the class. It does not say that an operation opened without Done() now throws CM010 when the class completes or another nested operation starts. The original review of RR-class-dsl-01 pointed out that this region omits operations. (b) source/timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj:33 names csharp-names.cs and model-types.cs as the linked runtime files and omits class-members.cs. (c) The ClassHierarchy Design region has an entry for its other lookups but none for the new Members(). Trigger (produced): the next reader of these files. Impact: the recorded intent is incomplete for the rule this task adds. Fix: add one sentence or entry in each of the three places. Recurrence: none needed beyond review.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes/class-hierarchy.cs:47

Violation, constructed. Build() and the generator can still report different rule ids when a general is not a declared class. ClassHierarchy adds every generalization to Parents, while GeneratorModelValidator keeps only those between declared classes. The deleted CheckInheritedMembers had the same filter. Trigger (constructed): Child has an attribute Name, Generalization("Child", "Unknown"), and an association gives the undeclared Unknown a role called Name. Build() then throws CM007 (redeclares a name inherited from 'Unknown') before it reaches CM005, while the generator reports only CM005. An inherited composition on Unknown similarly adds a runtime-only CM002. Impact: both sides still reject the model, but the runtime message points at the wrong cause. Fix: in the ClassHierarchy constructor, add a parent only when both names are in Classes. Recurrence: one more row in the parity table. Established by reading the code; no command was run. Wontfix rationale: constructed trigger, no org model has this setup, recorded once and does not block.

## Reviewer notes

I reviewed the full diff against the task, the goal restatement and the recorded Results, plus the code around it: both validators, the class and operation interpreters, the profile interpreter, the emitters, the runtime stereotype reader, the shared reader file list, and the existing conformance tests.

Correctness: the open-operation handling agrees on both sides, in the lambda form and the nested form. The composition count walks the class and its generals and is safe on cycles. ClassMembers keeps the earlier CM007 and CM008 checks and adds the inherited invariant and operation clashes that RR-class-dsl-09 named. CM019 covers applied stereotypes and their generals, and is reported once per declaration within a model. The one remaining disagreement I found needs an undeclared general plus a name clash. It is recorded as M3, constructed and wontfix.

Deletions: the three old member collections and the duplicate inherited-name checks are gone, as the card asked.

Tests: the parity table runs the same expression through the generator and the compiled builder for 15 invalid models. No existing assertion was loosened. It compares generator ids with the first error Build() throws, which is enough for the card's first step.

Record: Results and How to validate cover the build, the Generator and Conformance tests, both edited test files and the audit. The restatement matches the task, so there is no misread.

Conclusion: the implementation is sound. The open items are the missing CM019 documentation (M1) and three Design or comment updates (M2).
