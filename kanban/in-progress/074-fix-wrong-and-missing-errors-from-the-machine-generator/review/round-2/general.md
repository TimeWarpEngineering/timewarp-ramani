# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0182a857a61162be7bcfd1670090756b45cda286..0cda5720d7d0f06df9783f65c1767a2b3be5285b
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani/state-builder.submachine.cs:75

Opportunity (documentation drift). The Scope (SM025) paragraph did not say that history of either kind inside a machine used as a submachine is SM025. Fixed: it now says so, gives the reason (an inactive submachine has no snapshot slot, so a restore would lose the history), and limits the allowed shallow history to the containing machine's history over a submachine state. This agrees with the SM025 entry in ramani-diagnostics.cs.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region said the model is null after an SM012 or SM023 read failure. Fixed: it now says MachineModel is null for a placement failure (SM022) or when TState is not a concrete enum (SM012), and that a stopped read still returns a model with empty lists and error diagnostics, so callers must check the diagnostics. The TState case was missing from the round 1 finding, and the implementer was right to add it. MachineChainLocator has exactly these two paths that return an extraction with a null model.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:122

Opportunity. SM032 had no entry in the Design catalogue. Fixed: an SM032 Warning entry follows SM024. It covers both spellings, the source state and the states inside it, and why it is a warning. It matches ReportUnraisedViolations.

### M4 — Severity: nit — Status: fixed

- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:395

Opportunity. The nested invariant case could pass without generating anything. Fixed: it now asserts nestedRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem(), so a generator error that stops emission fails the test. The recorded run of this class passed 19 of 19.

## Reviewer notes

I reviewed the delta from 0182a857 to 0cda5720: three Design comments, one test assertion, and the updated Results record.

M1: the submachine Scope comment now separates the containing machine's shallow history, which is allowed, from any history inside a submachine, which is SM025. It agrees with the diagnostics catalogue.

M2: I read MachineChainLocator to check the new wording. A null model comes only from a placement failure or a TState that is not a concrete enum. Every other read, including a stopped one, returns a model with its diagnostics.

M3: the SM032 entry matches the check in the interpreter, which looks for an invariant on the source state or any state inside it.

M4: the added assertion closes the gap, because a chain with a generator error produces no source.

The Results record covers the fix pass: build, the edited test class, and audit. The only edit after the build was to a comment.

Conclusion: all four findings are fixed, there are no new findings, and the disposition is clean.
