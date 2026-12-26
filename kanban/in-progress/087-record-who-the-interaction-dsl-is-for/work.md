## Goal (implementer restatement)

- Record who the interaction DSL is for
- The interaction DSL stays, and its intended use is written down. Until there is a user, only unused code is deleted.
- **RR-uml-dsls-15:** Evidence gap: no org repository uses the interaction DSL.
- **RR-uml-dsls-03:** Constructed: A trace includes `neg` messages and every `critical` option.
- **RR-uml-dsls-04:** Constructed: The interaction rules treat only `alt` as exclusive, and forget `break` and replies.
- **RR-uml-dsls-05:** Constructed: `Fragment` accepts shapes that the trace then drops.
- **RR-uml-dsls-06:** Constructed: Names that match nothing, and repeated relationships, are accepted.
- **RR-uml-dsls-09:** An interaction is a tree, but it is stored as flat lists.
- **RR-diagrams-03:** Constructed: Two lifelines of the same class look the same.
- **Either way:** write the intended use in a Design region.
- **Only with a user:**
  - Store the interaction as a tree. Then fix `neg` and `critical`, the exclusive fragments, the operator enum and the unknown names.
  - Draw a lifeline as `name : Class`.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Do only the part under "Either way".

## Session

- Implementation by Codex on 2026-12-27 in the task 087 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:43:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 112f6aef-489b-4ce7-9827-1a727bdc0b22, max-turns 80, artifacts verdict.json — 2026-12-26T20:44:48Z

## Review

- Round 1: Done

## Notes

Task 057 found no product consumer. Task 018 identifies Pele as the reason for the model. The six conditional findings remain unchecked because task 087 explicitly limits this pass to the intended use.

## Results

The Design region of `Interaction` now explains how developers can specify message order and use the same model for trace tests and Pele sequence diagrams. The journal-entry example shows how to check that rejecting an unbalanced entry skips recording it. Runtime behavior is unchanged.

### How to validate

- Smoke — Compare the Design region in `source/timewarp-ramani-interactions/interaction.cs` with `PostingFlow.Definition()` and its trace assertions.
- Expect — The balanced path calls `Record` and replies `Posted`. The unbalanced path replies `Rejected` without calling `Record`. Confirmed by inspection.
- `./bin/dev build` passed with 285 warnings and zero errors.
- `tests/timewarp-ramani-interactions-tests/traces/posting.traces.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the suite.
- `tests/timewarp-ramani-interactions-tests/pele/sequence-diagram-snapshots.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the suite.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

### Review

- Round 1, effort 1, roster general, Claude Opus 5.6 (claude-opus-5-6), 2026-12-27.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- The host writes the framework, verdict, and merged findings under `review/`.
