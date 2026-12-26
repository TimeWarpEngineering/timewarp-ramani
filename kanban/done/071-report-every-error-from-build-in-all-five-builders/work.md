## Goal (implementer restatement)

- Report every error from `Build()`, in all five builders
- **RR-class-dsl-07:** `Build()` finds every error and reports only the first.
- **RR-uml-dsls-14:** Small types and helpers are copied into each package.
- **Change:** put every error message in the exception, one per line.
- **Also:** link one internal file with the ASCII identifier check into the interaction, use case and package projects. `csharp-names.cs` is not a replacement, because it rejects C# keywords.
- **Done when:** a model with two errors reports both, in each builder.
- **Where:** `C/class-model-builder.cs:254-268`; `C/object-model-builder.cs:56-63`.
- **Fix:** put every error message in the exception, one per line, through one helper that both builders use.
- **Where:** `I/interaction-builder.cs:371`; `U/use-case-model-builder.cs:200`; `P/package-model-builder.cs:135`.
- **Fix:** link one internal source file with the ASCII check into the three projects. The four public diagnostic records stay where they are.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Implementation: 01a2b4a0-0151-7fe0-8bae-5a480c63916d (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:16:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 847499d0-c754-4109-ad03-27e28f924f37, max-turns 120, artifacts verdict.json — 2026-12-26T23:18:21Z
- Fix pass 2 (2026-12-27) addressed round 1 finding M1.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:21:34Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The five builders still reported just the first blocking diagnostic. The interaction builder also stopped before checking remaining collaborators. All four diagnostic records already return Message from ToString(), so joining the records preserves their text.

## Results

All five builders now report every blocking validation error in one exception, one message per line in validator order. Class and object models share a helper that preserves warnings and nonblocking object invariant violations (OM009). Interaction validation includes the root and all referred interactions. Interaction, use case and package builders share one linked ASCII identifier check that permits C# keywords. The static Roslyn reader reports each validation error separately with its own rule ID and the source span of the failed call.

### How to validate

- Smoke by building a model with two invalid entries in each builder. For interactions, put one invalid receiver in the root and one in a referred interaction.
- Expect one InvalidOperationException with both messages on separate lines. A single error keeps its original message.
- `./bin/dev build` passed with 113 warnings and zero errors after fixing the new naming warnings.

The test command has no files parameter. None of the five edited files has a `#if !JARIBU_MULTI` guard. CI runs them as part of the suite. The compiled test classes also ran individually in sequence from the worktree root.

- `tests/timewarp-ramani-classes-tests/conformance/multiplicity.cs` passed 4 tests with `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-class Multiplicity_Given_`.
- `tests/timewarp-ramani-classes-tests/objects/classifier-conformance.cs` passed 5 tests with `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-class ClassifierConformance_Given_`.
- `tests/timewarp-ramani-interactions-tests/conformance/endpoints.cs` passed 4 tests with `tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests --filter-class Endpoints_Given_`.
- `tests/timewarp-ramani-packages-tests/conformance/references.cs` passed 6 tests with `tests/timewarp-ramani-packages-tests/bin/Release/net11.0/timewarp-ramani-packages-tests --filter-class References_Given_`.
- `tests/timewarp-ramani-usecases-tests/conformance/references.cs` passed 6 tests with `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests --filter-class References_Given_`.
- `ganda repo audit --fix` passed 48 checks with zero failures. The two advisory warnings concern build code style and the unmatched `_Imports.cs` pattern in .editorconfig.

#### Round 1 fix for M1

- Smoke by reading a use case named `a` with `.Associate("ghost", "a")` and `.Include("a", "a")` through the Roslyn reader.
- Expect UC001 then UC002 with separate messages at the same Build call. A multiline refusal without a rule ID stays intact as RMR009.
- `./bin/dev build` passed with 27 warnings and zero errors.
- `tests/timewarp-ramani-roslyn-tests/reader/replayed-models.cs` has no standalone guard, so CI runs it in the suite. All 9 tests passed locally with `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class ReplayedModels_Given_`.
- `ganda repo audit --fix` passed 48 checks with zero failures and two advisory warnings about build code style and an unmatched path.

### Review

- Round 1 (effort 2, roster `general`, headless Claude reviewer, reviewed `c311bc1`): 1 open bug (M1), 0 suggestions, 0 nits. Fixed in pass 2.
- M1: the static Roslyn reader (`ReaderDiagnostics.FromBuilder`) turns the new multi-line `Build()` message into one diagnostic under the first rule id. Fixed by splitting at rule prefixes and forwarding the full diagnostic list through replay, object and class readers.
- The implementer restatement matches the task. No misread.
- Round 2 (effort 2, roster `general`, headless Claude reviewer, reviewed `72fbafe`): M1 confirmed fixed by reading the delta. No new findings.
- Disposition: clean. Final counts: 1 bug fixed, 0 open, 0 wontfix. Rounds are under `review/round-1/` and `review/round-2/`.
