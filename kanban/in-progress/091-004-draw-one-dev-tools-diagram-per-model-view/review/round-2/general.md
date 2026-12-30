# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f23d37980fad9e86e8961b4919f05bf80b99fb4a..c1a999f52fce6d2c4abca00c26cf3986438962cf
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:50

Violation, fixed in f65d84d. A Model.Named(...)...Build() chain whose root does not bind vanished from the sidebar. The base fallback is now shared as WithUnreadChains, and the model view reader calls it with the start of every unified reading, so an unbound root becomes an entry with the compiler errors. Roots inside contribution methods are skipped. UnboundRoot_Should_KeepCompilerErrorsAndSkipContributionRoots covers both.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:43

Violation, fixed in f65d84d for the cases this finding named. A syntax error after the View call, or in the root when the view is in a contribution, was not reported and the view was drawn. Each view now takes the syntax errors of the whole root chain plus the contribution chain that declares it, without duplicates. SyntaxError_Should_BlockViewsAcrossTheRootAndContribution covers four arrangements. An error in a contribution that does not declare the view is a separate remaining case, recorded as M5.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:29

Opportunity, fixed in f65d84d. A model whose only view was skipped with a warning gave no entry. The root entry is now published whenever there are no views and there is any diagnostic or syntax error. A clean model with no views still publishes nothing. SkippedView_Should_ExplainTheMissingDrawing covers both.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-devtools/readme.md:32

Opportunity (documentation drift), fixed in f65d84d. The readme now says lifeline clicks work for the Interactions fragment reader and that clicking a lifeline in an interaction model view does nothing.

### M5 — Severity: bug — Status: open

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:43

Violation. A syntax error in a composed contribution is not reported when the view is declared elsewhere, and the view is drawn as if the file were clean. Only the root chain and the chain that declares the view are checked, so any other contribution that feeds the model is missed. The base reader's Design region and the readme say syntax errors inside the chain are diagnostics and any error suppresses the SVG. Trigger (produced, a missing comma mid-edit): root `Model.Named("Books").Compose(Add).View("Core", ViewKind.Class, v => v.Show("Entry")).Build()` with, in the same file, `static ModelBuilder Add(ModelBuilder model) => model.Package("Ledger", p => p.Class("Entry", c => c.Attribute("State" "string")));`. Checked with one targeted throwaway probe (`dotnet run` in /tmp against the built test DLLs), to see whether this case escapes the M2 fix: the SVG was drawn with zero diagnostics. The same happened with the view in contribution Add and the error in sibling contribution Other. The control, with the view and the error in the same contribution, reported CS1003 and drew nothing. Impact: a broken model draws as clean, depending on where the view is declared. My round 1 fix text for M2 did not ask for this case. Fix: collect syntax errors from the root chain and every contribution the model composes that is in this file, and give that one set to every view and to the no-views root entry. UnifiedReplay.Follow already visits each contribution, so the simplest source is a list of contribution spans exposed on UnifiedModelReading. That also removes the OuterChain special case for views. Do not scan every contribution method in the file, because a contribution this model does not compose must not block it. Update the Design region to match. Recurrence: add two rows to SyntaxError_Should_BlockViewsAcrossTheRootAndContribution, one with the view in the root and the error in the contribution, one with the error in a sibling contribution. Each should expect one CS1003 and a null SVG.

### M6 — Severity: nit — Status: open

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:52

Opportunity (duplicated fact). IsInsideContribution copies UnifiedReplay.IsContribution from TimeWarp.Ramani.Roslyn, including the "TimeWarp.Ramani.Models.ModelBuilder" type name string, and only a Design comment keeps the two in step. Trigger (produced by a later edit): someone changes the contribution rule in Roslyn. The DevTools copy then disagrees, and a valid nested root is listed as a chain that does not read, or an unread one is hidden. Impact: one rule with two owners. Fix: delete the copy and skip a chain when its root call binds to Model.Named, using the symbol or its candidate symbols as Classify does. ReadUnified omits a bound Model.Named root only when it sits inside a contribution, so a bound root missing from Models was skipped on purpose, and an unbound root is the case the fallback exists for. An unbound root inside a contribution would then be listed with its compiler errors, which is acceptable. The existing contribution-root test should still pass, because its nested root binds. Recurrence: with one owner for the rule there is nothing left to drift.

## Reviewer notes

Reviewed the fix delta f65d84d (the later commit c1a999f only touches the kitchen) against round 1 findings M1 to M4, task.md, the implementer restatement and the Readers section of documentation/unified-model.md. Also read the code the fix reaches: RamaniModelReader.ReadUnified, UnifiedReplay, ChainSyntax.CallSpan, RamaniSourceCompilation and the new tests. M1, M2, M3 and M4 are fixed as written, and new tests cover the first three. Moving the unread-chain fallback into WithUnreadChains and the chain walk into OuterChain leaves the six fragment readers with the same behavior. The restatement still matches the task, so there is no misread to record. No check was silenced or weakened: the fix adds tests and changes no existing assertion. The recorded Results cover the build, the three affected test classes and the audit. Two findings are new. M5 is a remaining gap in syntax error collection: contributions other than the one declaring the view are not checked, confirmed with one targeted probe. M6 is a duplicated contribution rule that a binding check can replace. Conclusion: one more small fix pass is needed before approval.
