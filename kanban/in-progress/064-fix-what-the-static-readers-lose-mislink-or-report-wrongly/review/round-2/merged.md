# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ad3a2298852ff6df9ff38654d126f1296f9f83ae..2290b20af6312dae778b285d82558e8d0b9848e6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/chain-elements.cs:50

Violation, now fixed. `Elements` dropped every call after one that Roslyn could not bind, so DevTools lost source links in a source-only compilation. Trigger (produced): ledger-objects.cs without the generated records. Impact: elements that were still drawn had no source link. Fix in 0bfb6060: a call with neither a symbol nor candidates is accepted when it is in `chainContext.Calls`, or when its chain starts at the parameter of a configure lambda passed to an accepted, named builder call. `Refuse` and calls on callback parameters stay rejected. Recurrence: DevTools tests now expect `capital` at line 49 of ledger-objects.cs and class E at line 6 of the inline model with a lambda-form `Operation<C>`. A Roslyn test expects the nested `Description` slot in `Elements`.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/objects/object-model-chain-reader.cs:11

Opportunity (documentation drift), now fixed. Two Design regions did not state the new error behavior. Trigger (produced): a reader of these files. Impact: the intent source missed a rule the code follows. Fix in 0bfb6060: the object reader's Design now states one RMR005 per unsupported lambda statement with the readable slots and links kept, and that a class model with errors reports its first error at its original location and is not drawn. The interaction replay's Design now states that BoundTo stops at the class model's first error. The object reader's text matches the code: `isRead` is false when any error is reported. Recurrence: none proposed for prose.

## Reviewer summary

Round 2 reviewed the changes since round 1 (ad3a2298 to 2290b20a). Both earlier findings are fixed and there are no new ones, so the disposition is clean.

M1 (lost source links): when a call has neither a symbol nor candidates, `Elements` now decides from the chain. It keeps calls on the main chain and calls on the parameter of a known builder configure lambda. It still rejects `Refuse` and calls on callback parameters. I compared the list of configure methods with every public builder method that takes a configure lambda, and none is missing. New DevTools tests cover both cases from round 1: `capital` in `ledger-objects.cs` links to line 49, and class E after a lambda-form `Operation<C>` links to line 6. A Roslyn test also checks that a slot inside a configure lambda stays in `Elements`.

M2 (Design regions): both files now state the error behaviour. I checked the object reader's text against the code: any error makes `CanRender` false, so the diagram is not drawn.

I did not run the build, tests or audit, and I ran no targeted check this round. The recorded results report a passing build, 22/22 Roslyn tests, 19/19 DevTools tests and a passing audit. The restated goal matches the card, so there is no misread. I updated the review notes in `work.md` and left the file unstaged.

The branch is 11 commits behind master, so CI on the merged result still matters.
