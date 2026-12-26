# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f2dcf87bfc2ba3626b2625ce3fd4d4341ae03d7e..ad3a2298852ff6df9ff38654d126f1296f9f83ae
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/replay/chain-elements.cs:50

Violation. `Elements` drops every main-chain call that follows a call Roslyn cannot bind, so DevTools loses the source link of elements it still draws. Trigger (produced): a source-only compilation without the generated records and enums, which is what RamaniSourceCompilation always builds. When an overloaded call fails and its overloads return different types (`Instance<T>`, `Operation<T>`), the next receiver has an error type. Later calls then have no symbol and no candidates, and `CandidateSymbols.IsEmpty` rejects them. Evidence: one targeted command, a scratch console app outside the worktree run with `dotnet run` against the built Release DLLs, to check this one suspected bug. For tests/timewarp-ramani-classes-tests/examples/ledger-objects.cs, `cash` reports OverloadResolutionFailure with 2 candidates. Every later Instance call (`capital`, the entry, its lines, `eur-100`, `usd-credit`) reports 0 candidates and an error-type receiver. `Elements` stops at line 48, and the drawn `capital` has no reference. In an inline class model, `.Class("C", c => c.Operation<C>(...Pre(...)))` followed by `.Class("E").Done()` draws E without a reference. The filter on master accepts any call whose receiver is a call, so by reading it these were collected before. Impact: a regression in the links this card sets out to correct, and `Elements` is incomplete without a diagnostic. Fix: when a call has neither a symbol nor candidates, decide from the chain instead of rejecting it. Accept it when it is one of `chainContext.Calls`, or when its chain starts at the parameter of a configure lambda passed to an accepted builder call. Keep rejecting calls on a behavior lambda's context parameter such as `log.Add`, and keep rejecting `Refuse` by name on this path too. Recurrence: a DevTools test that reads ledger-objects.cs and expects a reference for `capital`, and one class model test with a class declared after a lambda-form `Operation<T>` whose record is missing.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-ramani-roslyn/objects/object-model-chain-reader.cs:18

Opportunity (documentation drift). Two Design regions do not state the new error behavior. Trigger (produced): a reader of these files. The object reader's Design describes only a followed model and `Without a model (RMR007)`. It does not say that a class model with errors reports its own first error and is not rendered, or that each unsupported lambda statement gets RMR005 while the readable slots are kept. The Design at source/timewarp-ramani-roslyn/replay/interaction-replay.cs:9-12 names only the RMR001 skip, but `BoundTo` now stops the replay at the class model's first error. Impact: these regions are the intent source for the files, and they miss a rule the code now follows. Fix: add one sentence for each rule in the two regions. Recurrence: none proposed for prose.

## Reviewer notes

Reviewed the full diff against the card, the restated goal and the corrected findings in task 057, together with the call sites in the Roslyn reader, the class diagram writer and the DevTools provider. The writer now takes condition names, the guarded flag and stereotype names as input, and the old patching by position is gone. Line order is unchanged for run-time models. Both consumers of a followed class model report its first error at the original location. Mixed instance lambdas report each unsupported statement and keep the readable slots. The declaring kinds in DevTools now match builder methods that exist. The list of skipped cross-machine rules in the readme matches the comments of the generator's resolve step. The recorded results name the build, both test projects and the audit, and they cover the change except for the case in M1. The new `Elements` filter is the one defect: it relies on symbol binding, and binding stops after the first unresolved overload in a source-only compilation. One targeted check outside the worktree confirmed it. M2 is a small gap in two Design regions. No misread of the card.
