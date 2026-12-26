# Fix what the static readers lose, mislink or report wrongly

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-static-readers-02:** A class diagram read from source loses the `{pre, post, guarded}` marker.
- [ ] **RR-static-readers-03:** `Elements` lists calls that declare nothing, and DevTools can link a state to the wrong line.
- [ ] **RR-static-readers-04:** A class model with an error is reported as one the reader cannot follow.
- [ ] **RR-static-readers-05:** Constructed: the object reader drops statements it cannot read, without a diagnostic.
- [ ] **RR-static-readers-06:** Constructed: the reader follows three helper members, not the documented four.
- [ ] **RR-static-readers-10:** Documentation drift: a rename changed words in comments, and two readmes promise too much.
- [ ] **RR-x-03:** Documentation drift: the static reader says it reports the build's diagnostics, but it skips the rules that compare machines.

## What to do

- **Class diagrams:** keep the `{pre, post, guarded}` marker in `ToClassDb`.
- **`Elements`:** accept only calls to Ramani builder methods. Prefer a declaration over a reference when linking a state.
- **Object models:**
  - Report the class model's own first error instead of RMR007.
  - Report RMR005 for each statement in a mixed lambda that is not a call.
- **Texts:**
  - The readme should say three helper members, not four.
  - It should also say which rules between machines the reader does not run.
  - Correct the other comments in RR-static-readers-10, and add the three missing usings.

## Findings

### RR-static-readers-02

- **Where:** `R/classes/class-model-conversion.cs:130-144` and `:101-105`; the marker is written by `ClassDiagramWriter.Signature` in `source/timewarp-ramani-classes-pele/class-diagram-writer.cs`.
- **Fix:** let the writer take the marker facts and stereotype names as input, instead of drawing first and patching the result. That also removes the code that adds stereotypes and condition lines back by position.

### RR-static-readers-03

- **Where:** `RO/replay/chain-elements.cs:46-53` accepts any call on a lambda parameter, such as `log.Add("opened")`. `DT/readers/ramani-diagram-model-reader.cs:37-45` does not list `Submachine` as a declaring kind.
- **Fix:** accept only calls to Ramani builder methods, and let a declaration win over a reference.

### RR-static-readers-04

- **Where:** `R/objects/object-model-chain-reader.cs:45-61`; `R/classes/class-model-argument.cs:24-33`.
- **Fix:** when `Follow` returns a chain with errors, say that the class model has errors, and name the first one with its location.

### RR-static-readers-05

- **Where:** `RO/objects/object-model-chain-reader.cs:140-146`.
- **Fix:** report RMR005 for each statement that is not a call, and keep the rest of the reader.

### RR-static-readers-06

- **Where:** `RO/classes/class-model-argument.cs:22,37-54`; `RO/readme.md:68`.
- **Fix:** write three in the readme. Round 1 suggested one more loop step instead. That would also be correct, but nobody needs the fourth step.

### RR-static-readers-10

- **Fix:** correct the text, and add the three usings.

### RR-x-03

- **Where:** `source/timewarp-ramani-roslyn/readings/state-machine-reading.cs:5-7`; `source/timewarp-ramani-roslyn/readme.md:45`; `source/timewarp-ramani-roslyn/ramani-model-reader.cs:89-119`.
- **Fix:** correct the Design region and line 45. Sharing `ResolveSubmachines` with the reader is the larger option, and it is not worth doing while no product uses submachines.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T6 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
