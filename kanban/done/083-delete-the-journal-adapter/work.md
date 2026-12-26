## Session

- Implementer, task 083, 2026-12-27, claimed branch `task/083-delete-the-journal-adapter`.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:01:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session cb74a471-8eb4-4558-8577-a026c7bf5441, max-turns 200, artifacts verdict.json — 2026-12-26T20:04:03Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:06:03Z

## Goal (implementer restatement)

- Delete the journal adapter. No product will use the journal adapter.
- RR-hosts-05: MachineJournal accepts a machine with a do-activity, but does not journal it correctly.
- RR-hosts-06: No org product uses the journal adapter, and its one user removed it.
- RR-hosts-11: Documentation drift, a sample that does not compile, and comments that describe earlier code.
- Delete the project, its tests and its package entry.
- The three J/ rows are not needed if question 1 ends in deletion.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Ganda uses a published version, so this does not have to wait for the change there.
- M1: Correct the JSON shape and describe how hosts observe and store steps. Ramani leaves StepNumber null. Comments only.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The current MachineJournal still buffers observer steps and flushes after Send. Deletion removes that path and all three J/ comments. The other RR-hosts-11 rows already use MachineStepOutcome, list the direct Pele consumers, acknowledge the generated Task record and describe DiagramStage without a fixed page count. Ganda's package references belong to its separate repository.

## Results

Removed the unused TimeWarp.Ramani.Taratibu journal adapter and its tests, including the path that could miss do-activity steps. Removed both solution entries, the Taratibu dependency and the package from the release set. Updated documentation and comments to describe the remaining observation and restore APIs. Core runtime behavior is unchanged.

### How to validate

- Smoke — run `./bin/dev build`. Passed with 284 warnings and zero errors.
- Test discovery — no surviving tests reference MachineJournal or PublicPackagePublish. The deleted project contained the adapter tests. No test file has the standalone `#if !JARIBU_MULTI` guard. CI runs the remaining suite.
- Smoke — run `./bin/dev pack`. Passed locally without publishing.
- Expect — all 14 remaining packages pass package validation. No adapter package or dependency appears in the release set.
- `ganda repo audit --fix` passed 47 checks with zero failures and three advisories on build code style, workflow OIDC scope and the unmatched _Imports.cs pattern.

### Review

- Round 1, roster general, reviewed 28a068e. No bugs. The adapter, its tests, its package entry and its dependency are gone, and no org source uses its types.
- M1 (suggestion, open): some core Design comments still describe the deleted adapter, and the reworded JSON shape line in `machine-configuration.cs` contradicts the sentence after it.
- M2 (suggestion, wontfix): `MachineDefinitionChangedException.StepNumber` and two JSON name attributes have no user left in this repo. The card limits the change to what it names, so this is a follow-up.
- Fix pass 2 addressed M1 in all six files. M2 remains outside the card.
- Round 2, roster general, effort 1, reviewed a98244b. M1 is fixed: the delta changes comments only, and each reworded place matches the code. No new findings.
- Final counts: 0 open, 1 fixed (M1, suggestion), 1 wontfix (M2, suggestion).
- Disposition: accepted-exceptions. M2 is unused core API that the card does not name. It needs a follow-up task, which is not filed yet.
- Findings are under `review/round-1/` and `review/round-2/`.
