# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ebf05008189a9cf74af71371ef0f3733a890c5c9..16a42760fc4356228541ce9ceacca51514ea6c2e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:13

Violation. Stereotypes applied to association ends, associations and generalizations are dropped from the source-read drawing, although the task requires a cross-file-profile model to draw with its stereotypes and tagged values as the profile declares them. Trigger (produced): timewarp-architecture source/container-apps/web/features/admin/roles/roles-model.cs:79 and :86, and features/feedback/feedback-items-model.cs:57, apply DomainProfile.Owned on wholeEnd; the task Notes name Owned as one of the profile's stereotypes. The interpreter already reads them into ClassModelAssociation.Stereotypes1EquatableArray, Stereotypes2EquatableArray and StereotypesEquatableArray, and into ClassModelGeneralization.StereotypesEquatableArray. ToClassDb ignores all of these, and ToDefinition replays the ends with only NonNavigable. Impact: these models count as drawn, but the role line and relation end label lack «Owned», unlike the run-time RamaniClassDiagram output described in documentation/class-model-profiles.md:75. The limit appears only in this Design region; the DevTools readme and ## Results do not mention it. Fix: carry the end, association and generalization stereotype names in ClassDiagramFacts and use them in RoleLine, EndLabel and RelationTitle, as is done for attributes. Key them by element index or by both types and roles, because one pair of classes can have several associations. Then delete the Design sentence on line 13. Tags on these elements are not drawn at run time either, so names are enough. Recurrence: a test that draws one model with end, association and generalization stereotypes from source and compares its ClassDb relation labels and role-line stereotypes with the run-time ToClassDb.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:106

Opportunity. The new static tag formatting has branches no test covers. Trigger (produced): string, enum and multi-stereotype tags, which timewarp-architecture profiles use, such as Entity(Table, Schema) and RowForeignKey with a DeleteBehavior enum. The only in-repo assertions are `Capacity = 42` (int) and the omitted default in tests/timewarp-ramani-devtools-tests/reader/class-profiles.cs. Impact: a regression that quotes enum members (the interpreter stores them as strings, which is why line 108 special-cases IsEnum), or that loses the «Name» prefix when two stereotypes both have tags, would pass the suite. Fix: add a case in timewarp-ramani-roslyn-tests that reads a model from source with a string tag, an enum tag, a tag on an enumeration, and two tagged stereotypes on one class, and asserts ClassNode.TaggedValues, for example `{Table = "roles"}` and `{Persistence = View}`. Recurrence: comparing source-read with run-time TaggedValues for the same model keeps both paths in step; tests/timewarp-ramani-classes-tests/pele/stereotype-notation.cs already holds the run-time expectations.

## Reviewer notes

Reviewed the full product diff from the merge base to 16a4276, the kitchen task.md and work.md, the profile interpreter and static model records, the run-time TaggedValue formatting, the DevTools catalog builder and solution loader that supply SourceFile.Compilation, and the real ApplyProfile models in timewarp-architecture.

Compilation selection: returning the project compilation is valid because the catalog guarantees it contains the exact syntax tree. The Classes-only fallback keeps the project trees and avoids mixing framework sets. Other model kinds, and class models without ApplyProfile, keep the old single-file path. Missing profiles still fail in the interpreter, so no real error is hidden, and nothing builds or runs the target repository.

Tag drawing: declared parameter names come from the semantic model, defaults are omitted, enum members are unquoted, and the writer refactor keeps run-time output the same. The new InternalsVisibleTo from Classes to TimeWarp.Ramani.Roslyn follows the existing one on the Pele project and is needed for the internal TaggedValue constructor.

Docs: the DevTools readme and the compilation Design region describe the new cross-file behavior.

Recorded gates cover the change: build, 31/31, 41/41 and 234/234 tests, audit, and the architecture measurement. I did not rerun them.

Conclusion: the cross-file resolution is correct, but association-end, association and generalization stereotypes are still not drawn (M1), and the new tag formatting needs wider test coverage (M2).
