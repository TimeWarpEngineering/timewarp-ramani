# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 78e89ccd457f734bb92679d896db424a62ee4133..652b519466c7caf4021c7e6447c7aff521a830a1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/class-model-profiles.md:85

Opportunity (documentation drift). The change added the public error CM019, but no document named it. Fixed in 75424a2: the Diagnostics table has a CM019 row (Error, Generator), the Constraints bullet at line 34 says the generator reports CM019 when the method lacks public or static, and readme.md:6 lists CM013 to CM017 and CM019. The wording matches CheckConstraints in profile-interpreter.cs:393.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-classes/class-builder.cs:8

Opportunity. Design text beside the changed code was not updated. Fixed in 75424a2 in all three places: the ClassBuilder Design region states that an operation without Done() throws CM010 when the class completes or another nested operation starts, which matches RequireFinishedOperation and its two callers; the ClassHierarchy Design region has a Members entry; and the comment in timewarp-ramani-classes-generators.csproj names class-members.cs, which shared-reader.props lists.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes/class-hierarchy.cs:47

Violation, constructed. Build() and the generator can still report different rule ids when a general is not a declared class, because ClassHierarchy adds every generalization to Parents while GeneratorModelValidator keeps only those between declared classes. Trigger (constructed): Child has an attribute Name, Generalization("Child", "Unknown"), and an association gives the undeclared Unknown a role called Name. Build() then throws CM007 before it reaches CM005, while the generator reports only CM005. Impact: both sides still reject the model, but the runtime message points at the wrong cause. Fix: in the ClassHierarchy constructor, add a parent only when both names are in Classes. Recurrence: one more row in the parity table. Wontfix rationale: constructed trigger, no org model has this setup, recorded once and does not block. The fix pass did not change this code.

## Reviewer summary

Round 2 review of task 067 at 652b519. Both findings sent to the fix pass are fixed, I found nothing new, and no finding is open. The disposition is accepted-exceptions, because M3 stays wontfix.

The fix since round 1 changes only documentation and comments, in five files outside the kanban folder. I checked each new statement against the code it describes:
- M1: the profile guide now has a CM019 row and a sentence in the Constraints bullet, and readme.md names CM019. Both match the generator check, which reports a [StereotypeConstraint] method that is not both public and static.
- M2: the ClassBuilder and ClassHierarchy Design regions and the generator project comment now describe the unfinished-operation rule, Members() and class-members.cs correctly.

I ran no build, test, audit or targeted command. The recorded results for the fix pass are a build with 0 errors and an audit with 48 checks passed and 0 failed. No tests were rerun after the fix, which is reasonable for a change to comments and docs. The recorded round 1 test run left 111 tests outside its filter, so CI has to cover those.

The branch was 15 commits behind master in the local, unfetched context, so CI on the pull request should confirm it against current master.

I added a Review disposition section to the Results in work.md and left it unstaged for the host. The goal restatement still matches the task, so I recorded no misread.
