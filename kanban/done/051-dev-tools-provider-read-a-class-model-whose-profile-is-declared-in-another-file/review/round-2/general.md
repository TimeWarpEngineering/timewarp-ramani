# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 16a42760fc4356228541ce9ceacca51514ea6c2e..2ce89fe1242b2bfdd2295c9eb7300a7310344ca8
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/classes/class-model-conversion.cs:101

Violation, now fixed. Stereotypes applied to association ends, associations and generalizations were dropped from the source-read drawing, so «Owned» was missing from real timewarp-architecture models. Fix in 06fc188: ToClassDb fills ClassDiagramFacts.RelationStereotypes for each association, both of its ends and each generalization, and RoleLine, EndLabel and RelationTitle read the names from there. Matching by index is safe because ToDefinition replays both lists in order and ClassModelBuilder.Build copies them without reordering. Keys use reference equality, so parallel associations between the same two classes keep separate labels. Without facts, the writer still uses the element's own stereotypes, so run-time drawings are unchanged. The outdated Design sentence is gone. Recurrence: tests/timewarp-ramani-roslyn-tests/reader/profile-notation.cs compares source and run-time relation titles, end labels and role-line stereotypes.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-roslyn-tests/reader/profile-notation.cs:36

Opportunity, now done. The static tag formatting had been tested only with an int tag. CrossFileProfile_Should_MatchRuntimeNotation now reads a model whose profile is in storage-profile.cs. It asserts «Entity» {Table = "roles"} and «Storage» {Persistence = View} on Role, and {Size = 1} on the Scope enumeration. It also compares TaggedValues with the run-time diagram for Role, Grant and Scope, which keeps both paths in step.

## Reviewer notes

Reviewed the fix delta 16a4276..2ce89fe against M1, M2, the task and the recorded Results. I read class-model-conversion.cs and class-diagram-writer.cs in full, and checked the builder, the interpreter's association and generalization records, the callers of ToClassDb, the new test and its profile.

The index matching holds: the definition is always the replay of the same model, and neither replay nor Build reorders or filters. End 1 and end 2 map to the matching interpreter fields. An empty stereotype list still gives no relation title, so models without relation stereotypes draw as before. The run-time path passes no facts and keeps its behavior.

The new test compares source with run-time output, including two parallel relationships between the same classes and a non-navigable end that has no role line. Run-time expectations are asserted separately in stereotype-notation.cs, so the comparison has an independent anchor for relation titles and tags.

The Design region and Results now match the code. The recorded gates cover the change. Conclusion: no open findings.
