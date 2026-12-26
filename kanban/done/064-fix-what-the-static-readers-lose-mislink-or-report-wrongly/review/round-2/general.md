# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ad3a2298852ff6df9ff38654d126f1296f9f83ae..2290b20af6312dae778b285d82558e8d0b9848e6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/chain-elements.cs:50

Violation, now fixed. `Elements` dropped every call after one that Roslyn could not bind, so DevTools lost source links in a source-only compilation. Trigger (produced): ledger-objects.cs without the generated records. Impact: elements that were still drawn had no source link. Fix in 0bfb6060: a call with neither a symbol nor candidates is accepted when it is in `chainContext.Calls`, or when its chain starts at the parameter of a configure lambda passed to an accepted, named builder call. `Refuse` and calls on callback parameters stay rejected. Recurrence: DevTools tests now expect `capital` at line 49 of ledger-objects.cs and class E at line 6 of the inline model with a lambda-form `Operation<C>`. A Roslyn test expects the nested `Description` slot in `Elements`.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-roslyn/objects/object-model-chain-reader.cs:11

Opportunity (documentation drift), now fixed. Two Design regions did not state the new error behavior. Trigger (produced): a reader of these files. Impact: the intent source missed a rule the code follows. Fix in 0bfb6060: the object reader's Design now states one RMR005 per unsupported lambda statement with the readable slots and links kept, and that a class model with errors reports its first error at its original location and is not drawn. The interaction replay's Design now states that BoundTo stops at the class model's first error. The object reader's text matches the code: `isRead` is false when any error is reported. Recurrence: none proposed for prose.

## Reviewer notes

Reviewed the fix delta ad3a2298..2290b20a: the chain fallback in chain-elements.cs, the two Design regions, the new tests and the updated work.md record. The fallback runs only when Roslyn gives neither a symbol nor candidates, so calls that bind are judged as before. The configure-method list covers every public builder method in source that takes a configure lambda. Callback owners such as Pre are not on it, so calls inside callbacks stay out of `Elements`. The expected test lines match the fixtures. The Design text about skipping the drawing matches how the object reader sets `isRead`. The recorded build, both test projects and the audit cover the change. M1 and M2 are fixed, with no new findings and no misread of the card.
