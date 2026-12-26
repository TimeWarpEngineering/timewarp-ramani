# Compare the machine rules of `Build()` and the generator, and cache each machine alone

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 074

## Checklist

- [ ] **RR-machine-read-05:** The rules `Build()` enforces are written twice, and nothing compares the two.
- [ ] **RR-machine-read-06:** One changed chain re-emits every machine, and no test covers caching.
- [ ] **RR-machine-read-07:** Small helpers are duplicated between the two generators and inside the interpreter.

## What to do

- **First step:** one table of ill-formed machines, run through both sides. The enum alias in RR-machine-read-05 is a known difference.
- **Caching:** use `SelectMany`, and add a caching test. The cost was not measured.
- **Shared files:** link the three model files from the Sources project, and keep one copy of each interpreter helper. `timewarp-ramani-roslyn` compiles both folders today, so it must include the shared files only once.

## Findings

### RR-machine-read-05

- **Where:** SM023 in `G/interpreter/` (`machine-interpreter.cs:141-272`, `.regions.cs:147-189`, `.states.cs:266-311`, `.transitions.cs:243-288`, `.pseudostates.cs:174-212`, `.submachines.cs:55-145`); the same rules in `R/state-machine-builder.build.cs`, `R/state-machine-builder.resolve.cs`, `R/state-builder*.cs`, `R/transition-builder.cs`.
- **Fix:** start with the check, not a rewrite. Put the ill-formed chains in one table and run each through both sides: `Build()` throws, and the generator reports an error. Then share the pure helpers as source, as the class-model reader already does with `csharp-names.cs` and `model-types.cs` (`source/timewarp-ramani-classes-generators-sources/shared-reader.props:12-17`).

### RR-machine-read-06

- **Where:** `G/ramani-generator.cs:52-63` (one output over the whole array), `:65-75`; `G/models/location-info.cs:29-35`.
- **Fix:** expand the results with `SelectMany`, so each `MachineResult` is compared by value and cached alone.

### RR-machine-read-07

- **Fix:** link the three model files from the `Sources` project, and keep one copy of each interpreter helper.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T17 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
