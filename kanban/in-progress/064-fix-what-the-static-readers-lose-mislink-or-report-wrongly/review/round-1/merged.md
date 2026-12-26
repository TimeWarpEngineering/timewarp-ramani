# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f2dcf87bfc2ba3626b2625ce3fd4d4341ae03d7e..ad3a2298852ff6df9ff38654d126f1296f9f83ae
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/chain-elements.cs:50

Violation. `Elements` drops every main-chain call that follows a call Roslyn cannot bind, so DevTools loses the source link of elements it still draws. Trigger (produced): a source-only compilation without the generated records and enums, which is what RamaniSourceCompilation always builds. When an overloaded call fails and its overloads return different types (`Instance<T>`, `Operation<T>`), the next receiver has an error type. Later calls then have no symbol and no candidates, and `CandidateSymbols.IsEmpty` rejects them. Evidence: one targeted command, a scratch console app outside the worktree run with `dotnet run` against the built Release DLLs, to check this one suspected bug. For tests/timewarp-ramani-classes-tests/examples/ledger-objects.cs, `cash` reports OverloadResolutionFailure with 2 candidates. Every later Instance call (`capital`, the entry, its lines, `eur-100`, `usd-credit`) reports 0 candidates and an error-type receiver. `Elements` stops at line 48, and the drawn `capital` has no reference. In an inline class model, `.Class("C", c => c.Operation<C>(...Pre(...)))` followed by `.Class("E").Done()` draws E without a reference. The filter on master accepts any call whose receiver is a call, so by reading it these were collected before. Impact: a regression in the links this card sets out to correct, and `Elements` is incomplete without a diagnostic. Fix: when a call has neither a symbol nor candidates, decide from the chain instead of rejecting it. Accept it when it is one of `chainContext.Calls`, or when its chain starts at the parameter of a configure lambda passed to an accepted builder call. Keep rejecting calls on a behavior lambda's context parameter such as `log.Add`, and keep rejecting `Refuse` by name on this path too. Recurrence: a DevTools test that reads ledger-objects.cs and expects a reference for `capital`, and one class model test with a class declared after a lambda-form `Operation<T>` whose record is missing.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/objects/object-model-chain-reader.cs:18

Opportunity (documentation drift). Two Design regions do not state the new error behavior. Trigger (produced): a reader of these files. The object reader's Design describes only a followed model and `Without a model (RMR007)`. It does not say that a class model with errors reports its own first error and is not rendered, or that each unsupported lambda statement gets RMR005 while the readable slots are kept. The Design at source/timewarp-ramani-roslyn/replay/interaction-replay.cs:9-12 names only the RMR001 skip, but `BoundTo` now stops the replay at the class model's first error. Impact: these regions are the intent source for the files, and they miss a rule the code now follows. Fix: add one sentence for each rule in the two regions. Recurrence: none proposed for prose.

## Reviewer summary

Round 1 found one bug and one nit, so this needs a fix pass.

M1: the new `Elements` filter loses declarations. Once one call in a chain fails to bind, every later call on the main chain is dropped. This happens whenever the generated records and enums are missing, which is how DevTools always reads a file. In the repository's own `ledger-objects.cs`, the instance `capital` is still drawn but no longer links to its source line. A class declared after a lambda-form `Operation<T>` with a condition loses its link in the same way.

M2: two Design regions do not mention the new error behaviour.

The rest matches the card and the task 057 findings:
- the class diagram marker
- the class-model first error in both consumers
- one RMR005 per unsupported statement
- the three-helper text
- the list of skipped cross-machine rules
- the three usings and the comment corrections

The restated goal matches the card, so there is no misread.

I did not run the build, the tests or the audit; I relied on the recorded results. I ran one targeted check: a scratch console app outside the worktree, using the already built Release DLLs, to confirm M1. I removed it afterwards. I did not run the old code for comparison; that it kept these calls comes from reading master's filter. I added a short review note to `work.md` and left it unstaged.

The branch is 9 commits behind master.

## Reviewer detail

fix pass needed for open findings M1, M2
