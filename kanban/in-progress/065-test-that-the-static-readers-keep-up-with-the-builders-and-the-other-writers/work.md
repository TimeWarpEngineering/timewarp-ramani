## Goal (implementer restatement)

Test that the static readers keep up with the builders and the other writers
- **RR-static-readers-07:** Three writers hold the same state diagram mapping, and no test compares the static one.
- **RR-static-readers-08:** Nothing checks that the replay tables cover every builder method.
- **First test:** compare the state diagram statements of the three writers, with behavior text left out.
- **Second test:** use reflection to check that every public builder method has a case in the replay tables, except `Build`.
- **Fix:** a test that draws the example machines from source and from the built definition, and compares the statements. Behavior text differs by design, so pass the same text through `DescribeBehavior` or leave labels out.
- **Fix:** a test that lists the public methods of the seven builder types and checks that each name has a case. Reflection is fine in a test.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27, fix M1 by comparing the independent Mermaid mapping with generated Pele statements.

- 2026-12-27, implement task 065 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:39:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1901c94f-ca18-42b1-b4f7-0f344ee63984, max-turns 80, artifacts verdict.json — 2026-12-26T22:42:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:44:41Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

MachinePeleWriter and PeleSourceWriter share PeleWriter.Write. The runtime adapter calls the generated factory. MermaidEmitter.Diagram independently maps the machine to text. Compare that text with the generated statements before SetRootDoc resolves [*], then compare the resolved document with the static reader. Omit labels and generated divider IDs. The seven builder dispatch tables still use name switches, with InteractionBuilder dispatched in a separate method. The test checks names per receiver, so overloads share coverage.

## Results

Added two Roslyn regression tests. One compares the structure of Pele statements from the static reader and generated diagrams with the independent Mermaid output across ten example machines. The other reflects over seven builders and checks each public method name except Build against its receiver's replay cases.

Review: two rounds, effort 1, roster `general`. Disposition `clean`: 1 bug fixed (M1), 0 open, 0 wontfix. See `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

- Smoke — Run the two class filters below against the Release build. Neither test file has a standalone Jaribu guard. CI runs both in the test project.
- Expect — All ten diagrams agree on statement order, nesting, endpoints and styles. No public builder method name is missing from its replay table.
- `./bin/dev build` passed with five warnings and zero errors.
- `reader/machine-statements.cs` — `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class MachineStatements` passed (1/1) on the M1 fix pass across all ten machines.
- `reader/replay-coverage.cs` — `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class ReplayCoverage` passed (1/1) on the initial pass.
- `global-usings.cs` is shared test support compiled by the build, with no standalone test.
- `ganda repo audit --fix` passed with 48 checks, zero failures and two warnings (build-code-style and written-paths).
