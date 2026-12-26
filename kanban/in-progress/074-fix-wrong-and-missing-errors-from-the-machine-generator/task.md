# Fix wrong and missing errors from the machine generator

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-machine-read-01:** A submachine chain that cannot be read causes false SM017 errors on the machine that contains it.
- [x] **RR-machine-read-03:** Constructed: the behavior check accepts code the generator cannot copy, and rejects one legal pattern.
- [x] **RR-machine-read-04:** Constructed: `.On<InvariantViolated>()` is a violation handler at run time and a dead row in generated code.
- [x] **RR-machine-read-08:** Documentation drift: Design regions describe earlier versions of the code.
- [x] **RR-machine-read-09:** Evidence gap: a violation row that can never fire is not reported.
- [x] **RR-machine-dsl-08:** Constructed: `.OnViolation().ExitVia(name)` is accepted, and it can never work.
- [x] **RR-machine-emit-03:** An inactive submachine's history is lost on restore.

## What to do

- **False errors:** skip the point and context checks when the submachine already has an error.
- **Behavior check:** fix the four cases in RR-machine-read-03. Exempt only the member path being matched, so a real capture inside a subpattern is still found.
- **Violation rows:**
  - Set `IsViolation` for `.On<InvariantViolated>()`.
  - Refuse an exit point on violation and fault rows, in `Build()` too.
  - Warn about a violation row that can never fire.
- **Submachine history:** report SM025, because a restore loses it.
- **Comments:** correct them, and delete the id lists that go out of date.

## Findings

### RR-machine-read-01

- **Where:** `G/ramani-generator.submachines.cs:81-156` (the checks); `G/interpreter/machine-interpreter.cs:131-134` (a stopped read returns empty arrays); `G/locators/machine-chain-locator.cs:170-204` (a model is built from them anyway).
- **Fix:** in `ResolveSubmachines`, skip the entry point, exit point and context checks when the submachine already has an error. `ReportFailedSubmachines` then reports SM022. Returning a null model from the locator would also work, but then a second chain in the same type would be generated in place of the broken one.

### RR-machine-read-03

- **Where:** `G/interpreter/machine-interpreter.arguments.cs:225-260` (`ReadMethodGroup`), `:262-313` (`FindCapture`, `IsCapture`, `IsImplicitThis`).
- **Fix:** - Reject a method group whose symbol is `IsAsync` and returns void.
  - Check `SimpleNameSyntax` instead of `IdentifierNameSyntax`.
  - Report SM012 for file-local types.
  - Treat a name inside a subpattern as a member of the matched object.

### RR-machine-read-04

- **Where:** `G/interpreter/machine-interpreter.transitions.cs:47-57` (rejects only the two doActivity records), `:66-69` (no `IsViolation`); `G/interpreter/machine-interpreter.refusals.cs:301-302`.
- **Fix:** set `IsViolation` in `DispatchOn` when the signal type is `InvariantViolated`. That matches the run-time builder in one line.

### RR-machine-read-08

- **Fix:** correct the lines above. Delete the id lists in the Purpose and pipeline comments, because the descriptors and `AnalyzerReleases.Unshipped.md` already hold them.

### RR-machine-read-09

- **Where:** `G/interpreter/machine-interpreter.deferral-invariants.cs:45-62`. Compare `ReportUnraisedFaults` in `G/interpreter/machine-interpreter.activities.cs:103-117`.
- **Fix:** report it as a Warning with the same check as SM024, or write down why it is allowed.

### RR-machine-dsl-08

- **Where:** `R/transition-builder.cs:228` (tests internal, local and pseudostate targets, but not `ExitPointName`). The generator has the same gap (`source/timewarp-ramani-generators/interpreter/machine-interpreter.transitions.cs:262`).
- **Fix:** add `ExitPointName is not null` to the check, and the matching case in the generator. A fault row has the same problem for the same reason.

### RR-machine-emit-03

- **Where:** `E/machine-emitter.submachine-states.cs:167-180` writes a slot only for an active submachine. `E/machine-emitter.submachine-protocol.cs:240-250` does not clear history when the submachine ends.
- **Fix:** report SM025 for history inside a submachine. This is the smallest fix, and no product uses a submachine. If one needs the combination, write the slot instead, and change the restore checks with it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
