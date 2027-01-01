# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 16a42760fc4356228541ce9ceacca51514ea6c2e..2ce89fe1242b2bfdd2295c9eb7300a7310344ca8
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:101

Violation, now fixed. Stereotypes applied to association ends, associations and generalizations were dropped from the source-read drawing, so «Owned» was missing from real timewarp-architecture models. Fix in 06fc188: ToClassDb fills ClassDiagramFacts.RelationStereotypes for each association, both of its ends and each generalization, and RoleLine, EndLabel and RelationTitle read the names from there. Matching by index is safe because ToDefinition replays both lists in order and ClassModelBuilder.Build copies them without reordering. Keys use reference equality, so parallel associations between the same two classes keep separate labels. Without facts, the writer still uses the element's own stereotypes, so run-time drawings are unchanged. The outdated Design sentence is gone. Recurrence: tests/timewarp-ramani-roslyn-tests/reader/profile-notation.cs compares source and run-time relation titles, end labels and role-line stereotypes.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-roslyn-tests/reader/profile-notation.cs:36

Opportunity, now done. The static tag formatting had been tested only with an int tag. CrossFileProfile_Should_MatchRuntimeNotation now reads a model whose profile is in storage-profile.cs. It asserts «Entity» {Table = "roles"} and «Storage» {Persistence = View} on Role, and {Size = 1} on the Scope enumeration. It also compares TaggedValues with the run-time diagram for Role, Grant and Scope, which keeps both paths in step.

## Reviewer summary

Round 2 review of task 051 at 2ce89fe, covering the fix in 06fc188. Both round 1 findings are fixed and I found no new ones. I reviewed by reading only and ran no build, tests or audit.

M1: a class model read from source now keeps the stereotype names on association ends, associations and generalizations. They appear on role lines, end labels and relation titles, the same places as in the run-time drawing. M2: a new test reads a model and its separate profile from source and compares the result with the run-time diagram, covering string, enum and enumeration tags and two tagged stereotypes on one class.

The recorded Results cover the fix: build with zero errors and five TW0007 warnings in unchanged examples, Roslyn tests 42/42, DevTools tests 31/31, Classes tests 234/234, and the audit with zero failures. The timewarp-architecture count is recorded as 16 of 16 original models and 19 of 19 current ones. The implementer restatement matches the task, so there is no misread to record. I added the review disposition (clean) to Results in work.md and left it unstaged for the host.
