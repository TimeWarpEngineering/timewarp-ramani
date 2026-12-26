# Read models with the compilation that DevTools gives

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-dev-tools#040

This waits for the next release of `TimeWarp.DevTools` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-static-readers-01:** DevTools cannot draw a machine that names a static method from another file, and both org product machines do.
- [ ] **RR-static-readers-09:** Each DevTools reader reads all six model kinds and keeps one.

## What to do

- **Change:** use the compilation from TimeWarpEngineering/timewarp-dev-tools#040 instead of one file with empty stand-ins. Share it, and what was read from it, between the readers.
- **Filing:** widen task 051 instead of making a second task. It has the same preferred fix, for class models whose profile is in another file.
- **Done when:** a fixture machine spread over two files draws, and so do the ganda and amuru machines.

## Findings

### RR-static-readers-01

- **Where:** `DT/ramani-source-compilation.cs:105-130` compiles one file and adds empty stand-ins for missing types. `GEN/interpreter/machine-interpreter.arguments.cs:225-247` needs the real method.
- **Fix:** give the readers a real compilation of the project. Open task 051 has the same preferred fix.

### RR-static-readers-09

- **Where:** `DT/readers/ramani-diagram-model-reader.cs:68-76`; `RO/ramani-model-reader.cs:45-85`.
- **Fix:** share the compilation and its readings between the readers, then filter by kind. Do it as part of RR-static-readers-01, not alone.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- This replaces the open task 051. Do what it asks here, and close it as done by this task.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T5 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
