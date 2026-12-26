## Goal (implementer restatement)

Confirm, then fix, the rejected refusal factory
- **RR-machine-read-02:** A refusal factory that uses a generated member is rejected as "not a Ramani builder call".
- **First step:** write a failing generator test for `.Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")`. If the test passes without a change, the finding is wrong and the task ends there.
- **Why:** the challenge could not settle this finding. A later compiler check supports it, but the generator itself was never run.
- **Change:** when several overloads fit, a lambda selects the one that takes a delegate.
- **Reach:** no product uses this overload today.
- **Where:** `G/interpreter/machine-interpreter.cs:312-326` (`ResolveCall`); `G/interpreter/machine-interpreter.dispatch.cs:77-91` (the message and the stop); `R/state-builder.refusals.cs:72`, `:81` (the two overloads).
- **Fix:** when several candidates fit, use the argument's syntax: a lambda selects the overload with a delegate parameter. Correct the Design sentence.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

Confirmed the arity-only fallback, dispatch rejection and the two one-argument Refuse overloads in the claimed worktree.

The original generator reported SM012 on Refuse<Stop> in both the nested Clean fixture and the isolated flat regression. After disambiguation, the nested fixture exposed a separate failure on the next State call. Roslyn returned no symbol and no candidates for that call after the invalid outer configuration lambda. Recovering calls without candidates is outside this card. The committed regression uses the flat builder and checks the emitted member access and compilation.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:35:54Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f698d6f2-368f-4a46-9925-362027df1fcc, max-turns 80, artifacts verdict.json — 2026-12-26T18:38:19Z

## Results

Fixed RR-machine-read-02 by selecting a unique delegate overload when a single lambda argument leaves multiple arity matches. The generator can now read a refusal factory that references the generated machine state. Updated the ResolveCall design comment and added a generator regression.

### How to validate

- Build with `./bin/dev build` — passed with 118 warnings and zero errors.
- Smoke for `tests/timewarp-ramani-tests/generator/ramani-generator.dynamic-refusal-diagnostics.cs` — `dotnet run --project tests/timewarp-ramani-tests -- --filter-class DynamicRefusalDiagnostics_Given_` passed all seven tests. The file has no standalone JARIBU_MULTI guard. CI runs it in the suite.
- Expect the generated factory to contain `ctx.Machine.State`, with no generator diagnostics or compilation errors. The original generator rejected the same chain with SM012.
- `ganda repo audit --fix` passed with 47 checks, zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Review disposition

- Rounds: 1. Effort 1, roster `general`. Reviewed commit 6fda848d8602a457321e3a3a0171a35d0d8eeeb1.
- Counts: 0 open, 0 fixed, 1 wontfix (nit).
- Disposition: `accepted-exceptions`.
- M1 (wontfix, constructed trigger): in the nested form, `.State(id, configure)` followed by another `.State(...)`, a behavior that reads a generated member still stops with SM012 on the second `State`. `.Entry` fails the same way, so this is an older limit of the generator and not part of this card. No open card covers it.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.

## Review

- Round 1: Done
