# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 4c5850a702a4c7d7506d011482a8a7c7a4f51249..03db8af8c84615b428a2a5f1b7c06c2348323d07
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-blazor/diagram-base.cs:4

Opportunity. The refactor deletes design reasons that the six razor files recorded and that are now stated nowhere in the Blazor project. Trigger (produced): this diff; the old StateMachineDiagram.razor header on master has them, and the new Design region does not. Missing: (1) why the SVG goes through AddMarkupContent unencoded at line 90: Pele escapes all text and drops unsafe links; (2) why the font is pinned: a page font would make drawn widths differ from measured ones, and a caller's style is appended last so it can still override on purpose; (3) why a JS-interop measurer is not the default: it breaks equality between prerender and hydration. Impact: the next editor sees raw markup output with no stated safety basis, and an inline style with no correctness reason. Fix: add those three points, one sentence each, to the Design region of diagram-base.cs, and say there that RenderOptions.FontFamily replaces the Arial default. Recurrence: the Design region on the single base is the one owner of these reasons.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-blazor/_Imports.razor:1

Opportunity (deletion). _Imports.razor is now dead. Trigger (produced): git ls-files 'source/timewarp-ramani-blazor/*.razor' lists only this file, because the change replaced all six razor components with .cs files. Its usings apply only to razor files in this project, and the new global-usings.cs supplies the namespaces the .cs files need. Impact: two lists of namespaces, one of which does nothing. Fix: delete source/timewarp-ramani-blazor/_Imports.razor. Recurrence: none needed; with the file gone, global-usings.cs is the only list.

## Reviewer notes

Reviewed the full diff against master, the deleted razor components, the Pele adapters' PinFont, the component tests, the demo pages and CSS, the recorded results and the six screenshots. Font: the wrapper uses RenderOptions.FontFamily when it is set and the Arial style otherwise, which matches the null check in PinFont; caller styles still come last. The Georgia test on ClassDiagram covers the shared base code path. Base component: the wrapper class, the data-machine, data-model and data-interaction attributes, the object diagram's use of the class model name, the attribute order, the reference-equality redraw check and the PeleException message all match the old components. Demo: DemoExample replaces six classes, DiagramStage owns name lookup and lazy building, and the demo-diagram class gives all six kinds the same overflow and alert styles. The recorded validation covers the change. No stale references to the removed types were found outside the kanban folder. Pages: each heading matches the selected list item and the active navigation tab, the story text describes the drawing, and the diagram sits inside its stage. On the class page the Claim to Worktree end labels overlap; that is Pele's label placement, which this change does not touch, so it is not a finding here. Conclusion: no correctness defects. Two open suggestions: restore the lost design reasons in diagram-base.cs (M1) and delete the unused _Imports.razor (M2).
