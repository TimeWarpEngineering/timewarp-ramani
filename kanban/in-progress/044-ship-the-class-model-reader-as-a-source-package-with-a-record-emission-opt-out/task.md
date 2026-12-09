# Ship the class-model reader as a source package with a record-emission opt-out

## Description

Let generators outside Ramani read a class model with Ramani's own interpreter, and let such a
generator own a model's code (architecture task 580, Decisions 2.1 = 2B and 2.3 = (a)).

Source: timewarp-architecture task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

## Requirements

- A `TimeWarp.Ramani.Classes.Generators.Sources` source package (contentFiles, `internal`)
  holding the locator, interpreter, equatable model and applied stereotypes. Ramani's own generator
  consumes it the same way, so there is one interpreter. Ramani already links `csharp-names.cs`
  and `model-types.cs` this way.
- `.Records(RecordEmission.Off)` on the chain turns off Ramani's record emission for that model,
  read syntactically before anything is emitted. A test proves no second type is emitted.
- Untyped operations (G4) are **not** in this task (Steven, Q2 (a)); they come with the later
  operations-in-the-model evaluation.

## Checklist

- [ ] Source package with the shared reader; Ramani's generator consumes it
- [ ] `.Records(RecordEmission.Off)` with a no-emission test
- [ ] Package docs for a consumer generator

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)

## Depends on

- 042
