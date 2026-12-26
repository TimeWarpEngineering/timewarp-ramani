## Goal (implementer restatement)

- Compare the machine rules of `Build()` and the generator, and cache each machine alone
- **RR-machine-read-05:** The rules `Build()` enforces are written twice, and nothing compares the two.
- **RR-machine-read-06:** One changed chain re-emits every machine, and no test covers caching.
- **RR-machine-read-07:** Small helpers are duplicated between the two generators and inside the interpreter.
- **First step:** one table of ill-formed machines, run through both sides. The enum alias in RR-machine-read-05 is a known difference.
- **Caching:** use `SelectMany`, and add a caching test. The cost was not measured.
- **Shared files:** link the three model files from the Sources project, and keep one copy of each interpreter helper. `timewarp-ramani-roslyn` compiles both folders today, so it must include the shared files only once.
- **Where:** SM023 in `G/interpreter/` (`machine-interpreter.cs:141-272`, `.regions.cs:147-189`, `.states.cs:266-311`, `.transitions.cs:243-288`, `.pseudostates.cs:174-212`, `.submachines.cs:55-145`); the same rules in `R/state-machine-builder.build.cs`, `R/state-machine-builder.resolve.cs`, `R/state-builder*.cs`, `R/transition-builder.cs`.
- **Fix:** start with the check, not a rewrite. Put the ill-formed chains in one table and run each through both sides: `Build()` throws, and the generator reports an error. Then share the pure helpers as source, as the class-model reader already does with `csharp-names.cs` and `model-types.cs` (`source/timewarp-ramani-classes-generators-sources/shared-reader.props:12-17`).
- **Where:** `G/ramani-generator.cs:52-63` (one output over the whole array), `:65-75`; `G/models/location-info.cs:29-35`.
- **Fix:** expand the results with `SelectMany`, so each `MachineResult` is compared by value and cached alone.
- **Fix:** link the three model files from the `Sources` project, and keep one copy of each interpreter helper.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

Task 075 implementation in the claimed worktree.

Confirmed the array-wide output, the three duplicate model files and the repeated trigger, receiver, name and connection point helpers on the claimed branch. Task 074 is in its history. The Roslyn reader already imports the canonical models through shared-reader.props. Removing the machine copies leaves one definition of each.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:20:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0911124e-c35e-4a29-a8a7-94d6ca2f2ff3, max-turns 120, artifacts verdict.json — 2026-12-26T19:23:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:26:34Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:31:58Z

## Results

Compare 76 machine chains against the runtime builder and generator. Both reject 75 chains. Each case checks the diagnostic ID and message in its own source file. Each runtime rejection must match the expected exception type and a rule-specific message fragment. The enum alias remains an explicit exception because the builder compares values and the generator compares names. Resolve cross-machine references together, then use SelectMany so Roslyn caches each source output independently. Share the three model files and consolidate trigger registration, expression unwrapping, constant names and connection point validation.

### How to validate

- Smoke — run `dotnet tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests.dll --filter-class RamaniGeneratorTests` after the build. All 175 tests passed on the initial implementation.
- Expect — editing First changes its source output while Second stays cached. The parity table expects SM004 for missing initials, SM007 for history on a leaf, SM011 for a transition across orthogonal regions and SM023 for the remaining chains. Only the enum alias builds successfully.
- `./bin/dev build` passed with 45 warnings and zero errors on the final incremental build.
- `generator/ramani-generator.machine-rules.cs` has no standalone JARIBU_MULTI guard. Fix pass 3 ran `dotnet tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests.dll --filter-class MachineRules_Given_` and both tests passed.
- `generator/ramani-generator-driver.cs` is shared test support with no standalone guard. The compiled suite exercised it. CI runs the full project.
- `ganda repo audit --fix` reported 46 passed, 0 failed and 4 warnings. The report lists build-code-style, pull-request-id-token, written-paths and an informational kanban-landed entry for task 078.

### Fix pass 3

- M3 added 28 cases covering vertex collisions, undeclared branch and entry targets, initial states, orthogonal regions, missing transition targets, violation targets, all eleven forbidden submachine calls and conflicting entry references.
- M4 checks the builder message for every exception. DuplicateRegion must identify the duplicate name and DoneInLambda must identify the lambda, so a later validation failure cannot satisfy either row.

### Fix pass 2

- M1 added 34 cases for initial states, regions, history, builder completion, behaviors, choices, refusal and deferral, invariants, pump events and connection points. The Design region explains why the shared table uses a leaf state for SM007.
- M2 updated the Design note for ReadName and ReadConstantName to describe the name kind in SM012.

### Review

- Round 1, roster general, effort 2, at 5ffab842. Two findings open: M1 suggestion (the parity table leaves out most of the duplicated rules), M2 nit (the `ReadName` Design note is out of date). No disposition yet.
- Round 2, roster general, effort 2, at a864bd54. M1 and M2 fixed. Two new findings open: M3 suggestion (shared rules that round 1 did not list still have no parity row), M4 nit (two rows cannot detect removal of their `Build()` rule). No disposition yet.
- Round 3, roster general, effort 2, at 669e88f2. M3 and M4 fixed, no new findings. Final counts: 0 open, 4 fixed (2 suggestions, 2 nits), 0 wontfix. Disposition: clean. The rounds are under `review/round-N/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Blocked — open M3, M4
- Round 3: Done
