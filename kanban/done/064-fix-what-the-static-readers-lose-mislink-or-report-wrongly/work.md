## Goal (implementer restatement)

Fix what the static readers lose, mislink or report wrongly
- **RR-static-readers-02:** A class diagram read from source loses the `{pre, post, guarded}` marker.
- **RR-static-readers-03:** `Elements` lists calls that declare nothing, and DevTools can link a state to the wrong line.
- **RR-static-readers-04:** A class model with an error is reported as one the reader cannot follow.
- **RR-static-readers-05:** Constructed: the object reader drops statements it cannot read, without a diagnostic.
- **RR-static-readers-06:** Constructed: the reader follows three helper members, not the documented four.
- **RR-static-readers-10:** Documentation drift: a rename changed words in comments, and two readmes promise too much.
- **RR-x-03:** Documentation drift: the static reader says it reports the build's diagnostics, but it skips the rules that compare machines.
- **Class diagrams:** keep the `{pre, post, guarded}` marker in `ToClassDb`.
- **`Elements`:** accept only calls to Ramani builder methods. Prefer a declaration over a reference when linking a state.
- **Object models:**
  - Report the class model's own first error instead of RMR007.
  - Report RMR005 for each statement in a mixed lambda that is not a call.
- **Texts:**
  - The readme should say three helper members, not four.
  - It should also say which rules between machines the reader does not run.
  - Correct the other comments in RR-static-readers-10, and add the three missing usings.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

Implementer pass in the claimed task 064 worktree.

Verified the findings against the current sources and task 057. The first Roslyn run exposed a missing JournalEntry element when generated records were unavailable. The filter now accepts an unresolved overload only when Roslyn supplies candidates and all are Ramani builder methods.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:16:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e35a392b-28d3-4258-a769-b62ca4f051ec, max-turns 120, artifacts verdict.json — 2026-12-26T22:21:00Z

Fix pass for M1 and M2. Preserve source references after unresolved overloads and document both readers’ error handling.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:25:59Z

## Results

The class diagram writer now uses source condition names, guarding and stereotypes while drawing each member. When missing generated records leave later calls without symbols or candidates, the reader follows the main chain and recognized builder configuration lambdas to preserve source links. Named elements exclude unrelated calls and refusal reasons, and DevTools prefers declarations including submachines. Object and interaction readings report the first class-model error at its original location. Mixed instance lambdas retain readable slots and report each unsupported statement. The reader documentation describes the three-helper limit and skipped cross-machine checks, and DevTools supplies the missing framework usings.

### How to validate

Smoke — Run the compiled Roslyn and DevTools test projects after the Release build. Inspect the ledger operation, door callback, submachine reference, invalid class model and mixed instance lambda cases. Check the ledger after cash and the inline class following Operation<C>.

Expect — Post has its guarded pre/post marker and condition names. Callback calls are absent. Walking links to Submachine. Both consumers preserve the CM diagnostic and span. The mixed lambda reports two RMR005 errors and retains both slots. DevTools links capital to line 49 and E to line 6. The nested Description slot remains in Elements.

- `./bin/dev build` passed with 0 errors and 4 warnings outside the changed files on the final incremental build.
- `tests/timewarp-ramani-roslyn-tests/reader/generator-models.cs` passed in `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests` (22/22).
- `tests/timewarp-ramani-roslyn-tests/reader/object-models.cs` passed in the same Roslyn run.
- `tests/timewarp-ramani-devtools-tests/reader/diagram-readers.cs` passed in `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests` (19/19).

- `ganda repo audit --fix` passed with 48 checks, 0 failures and two advisories on build code style and the unmatched `_Imports.cs` editorconfig pattern.

All three files lack the standalone JARIBU_MULTI guard. CI runs them as part of the full suite.

### Fix pass

- M1 addressed by the chain fallback and regression tests. The first inline example failed because its predicate lacked the required static modifier. The corrected fixture and both suites passed.
- M2 addressed in the object reader and interaction replay Design regions.

### Review

- Round 1 (effort 2, axis `general`) at ad3a2298: 1 bug open (M1), 1 nit open (M2). A fix pass followed.
- Round 2 (effort 1, axis `general`) at 2290b20a, fix delta only: M1 and M2 fixed, no new findings.
- Final counts: 1 bug fixed, 1 nit fixed, 0 open, 0 wontfix. Disposition: clean.
- The restated goal matches the card. No misread.
- Findings are in `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
