# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ebf05008189a9cf74af71371ef0f3733a890c5c9..16a42760fc4356228541ce9ceacca51514ea6c2e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:13

Violation. Stereotypes applied to association ends, associations and generalizations are dropped from the source-read drawing, although the task requires a cross-file-profile model to draw with its stereotypes and tagged values as the profile declares them. Trigger (produced): timewarp-architecture source/container-apps/web/features/admin/roles/roles-model.cs:79 and :86, and features/feedback/feedback-items-model.cs:57, apply DomainProfile.Owned on wholeEnd; the task Notes name Owned as one of the profile's stereotypes. The interpreter already reads them into ClassModelAssociation.Stereotypes1EquatableArray, Stereotypes2EquatableArray and StereotypesEquatableArray, and into ClassModelGeneralization.StereotypesEquatableArray. ToClassDb ignores all of these, and ToDefinition replays the ends with only NonNavigable. Impact: these models count as drawn, but the role line and relation end label lack «Owned», unlike the run-time RamaniClassDiagram output described in documentation/class-model-profiles.md:75. The limit appears only in this Design region; the DevTools readme and ## Results do not mention it. Fix: carry the end, association and generalization stereotype names in ClassDiagramFacts and use them in RoleLine, EndLabel and RelationTitle, as is done for attributes. Key them by element index or by both types and roles, because one pair of classes can have several associations. Then delete the Design sentence on line 13. Tags on these elements are not drawn at run time either, so names are enough. Recurrence: a test that draws one model with end, association and generalization stereotypes from source and compares its ClassDb relation labels and role-line stereotypes with the run-time ToClassDb.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:106

Opportunity. The new static tag formatting has branches no test covers. Trigger (produced): string, enum and multi-stereotype tags, which timewarp-architecture profiles use, such as Entity(Table, Schema) and RowForeignKey with a DeleteBehavior enum. The only in-repo assertions are `Capacity = 42` (int) and the omitted default in tests/timewarp-ramani-devtools-tests/reader/class-profiles.cs. Impact: a regression that quotes enum members (the interpreter stores them as strings, which is why line 108 special-cases IsEnum), or that loses the «Name» prefix when two stereotypes both have tags, would pass the suite. Fix: add a case in timewarp-ramani-roslyn-tests that reads a model from source with a string tag, an enum tag, a tag on an enumeration, and two tagged stereotypes on one class, and asserts ClassNode.TaggedValues, for example `{Table = "roles"}` and `{Persistence = View}`. Recurrence: comparing source-read with run-time TaggedValues for the same model keeps both paths in step; tests/timewarp-ramani-classes-tests/pele/stereotype-notation.cs already holds the run-time expectations.

## Reviewer summary

Round 1 review of task 051 at 16a4276, by reading only; I ran no build, tests or audit.

The approach is sound. Class models that call ApplyProfile now bind against the project compilation the Diagrams catalog supplies, so cross-file profiles and stereotype records resolve for real. A missing profile still reports CM010 and CM015. Class and enumeration tags now reach the drawing with their declared parameter names. The recorded Results cover the build, the three test executables, the audit and the timewarp-architecture measurement (16 of 16 original models, 19 of 19 current).

Two findings are open. M1 (bug): stereotypes on association ends, associations and generalizations are read but never drawn from source, so «Owned» is missing from real timewarp-architecture models. The task asks for models to draw with their stereotypes, and Results does not mention the gap. M2 (suggestion): the new static tag formatting is tested only with an int tag.

The implementer restatement matches the task, so I recorded no misread. The round lists no evidence files. I wrote no kitchen files, and the review disposition in Results waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2
