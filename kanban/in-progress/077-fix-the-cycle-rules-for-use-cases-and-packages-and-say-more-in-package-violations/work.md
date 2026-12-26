## Goal (implementer restatement)

Fix the cycle rules for use cases and packages, and say more in package violations
- **RR-uml-dsls-01:** Constructed: UC002 follows an extend in the opposite direction to a run, so it misses a real cycle.
- **RR-uml-dsls-02:** Constructed: PK005 misses a cycle that goes through an inherited allowance.
- **RR-uml-dsls-06:** Constructed: Names that match nothing, and repeated relationships, are accepted.
- **RR-uml-dsls-11:** A package violation does not say which observed edge caused it.
- **RR-uml-dsls-12:** The one real package model has to work around the DSL.
- **RR-uml-dsls-16:** Documentation drift: three Design regions do not match the code.
- **UC002:** turn the extend edge round, and change the test that pins it. Keep the visiting set in `use-case-trace.cs`, let it throw, and correct its comment.
- **PK005:** build the graph from `AllowedTargets`, and keep each edge's `allowCycle` mark.
- **Use case names:** refuse unknown names and repeated relationships.
- **Packages:** add the observed edge to `PackageViolation`, and `because:` to `Depends`. Do not add the other two words from RR-uml-dsls-12.
- **Fix:** add gates to IN001, and refuse a gate named like a lifeline. In both `Play` methods, throw for a name the model does not have. Refuse a repeated include, extend, association or generalization in the builder.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Correct the Design regions for execution bars in later alt operands, break in an enclosing operand, and the visiting set.

## Session

- Task 077 implementation in the claimed worktree, Codex, uncapped.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:08:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 584430b5-91d7-4a1e-a6aa-12a00e9cd6cd, max-turns 120, artifacts verdict.json — 2026-12-26T19:11:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:13:23Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Addressed M1–M3 in the Design regions. UC002 follows playback, the builder rejects duplicate declarations, and PK005 uses the same isolation-aware allowances as conformance. No runtime behavior changed.

- Verified the findings against the claimed tree. The explicit UC002 instruction keeps the visiting set and makes re-entry throw.
- An extend repeats when its endpoints, ordered points and condition match. Trace scenario names resolve against the interaction and its collaborators.
- The first fixture run exposed two isolation failures. PK005 now excludes inherited edges blocked by PK012. The open sibling fixture explicitly allows its two-way cycle. The isolated fixture needs no marks.

## Results

UC002 now follows extensions in playback order. PK005 checks inherited allowances with their original cycle marks and respects sibling isolation. The builders and traces reject duplicate relationships, invalid gates and unknown names. Package violations carry the observed dependency, and Depends preserves an optional reason through Roslyn replay. Updated the three Design comments and added regression coverage.

### Review disposition

- Disposition: clean after two rounds with one general reviewer (effort 2, then effort 1).
- Final counts: 0 open, 3 fixed (M1 suggestion, M2 nit, M3 nit), 0 wontfix.
- The round 1 fixes changed Design text and removed one inline comment. They changed no behavior.
- Trail: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- `./bin/dev build` passed with 135 warnings and zero errors on the final build.
- Smoke each changed fixture with `tests/<project>/bin/Release/net11.0/<project> --filter-class <fixture>` in sequence. These files lack the standalone guard and the dev test command has no files parameter. CI runs the full suite.
- `tests/timewarp-ramani-interactions-tests/conformance/endpoints.cs` — `--filter-class Endpoints_Given_` passed 3. Expect IN001 for invalid gates and exceptions for unknown scenario names.
- `tests/timewarp-ramani-packages-tests/conformance/check.cs` — `--filter-class Check_Given_` passed 14. Expect the exact source edge on PK011 and isolation enforced on inherited allowances.
- `tests/timewarp-ramani-packages-tests/conformance/cycles.cs` — `--filter-class Cycles_Given_` passed 7. Expect PK005 unless all cycle edges are marked.
- `tests/timewarp-ramani-roslyn-tests/reader/unreadable-arguments.cs` — `--filter-class UnreadableArguments_Given_` passed 6. Expect the named reason to survive replay.
- `tests/timewarp-ramani-usecases-tests/conformance/include-extend-cycles.cs` — `--filter-class IncludeExtendCycles_Given_` passed 7. Expect UC002 for re-entry, two visits on independent branches and errors on duplicate relationships or unknown names.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

#### Round 1 fixes

- `./bin/dev build` passed with zero warnings and zero errors.
- Smoke `tests/timewarp-ramani-usecases-tests/conformance/include-extend-cycles.cs` with `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests --filter-class IncludeExtendCycles_Given_`. All seven passed. Expect UC002 for the mixed include and extend cycle. The fixture has no standalone guard and CI runs the full suite.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).
