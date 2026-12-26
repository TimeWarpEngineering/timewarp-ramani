# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 78e89ccd457f734bb92679d896db424a62ee4133..652b519466c7caf4021c7e6447c7aff521a830a1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/class-model-profiles.md:85

Opportunity (documentation drift). The change added the public error CM019, but no document named it. Fixed in 75424a2: the Diagnostics table has a CM019 row (Error, Generator), the Constraints bullet at line 34 says the generator reports CM019 when the method lacks public or static, and readme.md:6 lists CM013 to CM017 and CM019. The wording matches CheckConstraints in profile-interpreter.cs:393.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-classes/class-builder.cs:8

Opportunity. Design text beside the changed code was not updated. Fixed in 75424a2 in all three places: the ClassBuilder Design region states that an operation without Done() throws CM010 when the class completes or another nested operation starts, which matches RequireFinishedOperation and its two callers; the ClassHierarchy Design region has a Members entry; and the comment in timewarp-ramani-classes-generators.csproj names class-members.cs, which shared-reader.props lists.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes/class-hierarchy.cs:47

Violation, constructed. Build() and the generator can still report different rule ids when a general is not a declared class, because ClassHierarchy adds every generalization to Parents while GeneratorModelValidator keeps only those between declared classes. Trigger (constructed): Child has an attribute Name, Generalization("Child", "Unknown"), and an association gives the undeclared Unknown a role called Name. Build() then throws CM007 before it reaches CM005, while the generator reports only CM005. Impact: both sides still reject the model, but the runtime message points at the wrong cause. Fix: in the ClassHierarchy constructor, add a parent only when both names are in Classes. Recurrence: one more row in the parity table. Wontfix rationale: constructed trigger, no org model has this setup, recorded once and does not block. The fix pass did not change this code.

## Reviewer notes

Reviewed the changes since round 1 (78e89cc..652b519). Outside the kanban folder they are documentation and comments in five files: class-model-profiles.md, readme.md, the generator csproj comment, and the Design regions of class-builder.cs and class-hierarchy.cs. I compared each new statement with the code: CheckConstraints for CM019, RequireFinishedOperation and its callers for CM010, ClassHierarchy.Members, and the file list in shared-reader.props. All of them are accurate. M1 and M2 are fixed. M3 remains wontfix as a constructed trigger, and its code is unchanged. I found no new defects. The recorded build and audit results cover a change of this kind, and the goal restatement matches the task.
