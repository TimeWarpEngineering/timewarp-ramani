## Goal (implementer restatement)

Delete the Mermaid sequence writer and the rules that can never apply
- **RR-uml-dsls-07:** Constructed: The public `Validate` reports a false IN008 for an interaction with collaborators.
- **RR-uml-dsls-08:** The Mermaid sequence writer has no user, and repeats the Pele writer.
- **RR-uml-dsls-10:** Some rules, properties and guards can never have an effect.
- **RR-uml-dsls-16:** Documentation drift: three Design regions do not match the code.
- **First step:** move the activation tests to the Pele writer. Then delete `SequenceDiagram`.
- **Also delete:** IN005, and the unused severities in Interactions and Packages. Use cases keep theirs.
- **Smaller changes:** add collaborators to the default catalog of `Validate`, and correct the `break` comment.
- **Where:** `I/definition-validator.cs:27-40`.
- **Fix:** make the three `Validate` methods internal and remove the default catalog. The test projects already have access to internals. The two org tests drop that line.
- **Where:** `I/sequence-diagram.cs` (494 lines); `IPELE/sequence-diagram-writer.cs` and `sequence-diagram-writer.bars.cs`.
- **Fix:** delete `SequenceDiagram`, its fixtures and its tests, and update the glossary entry "Execution specification". The activation tests check useful rules, so move them to the Pele writer first.
- **Fix:** delete them. `UseCases` has a warning rule (UC008), so its severity and `Diagnostics` stay.
- **Fix:** correct the first two. The third is corrected together with RR-uml-dsls-01.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Fix pass 2, Codex, 2026-12-27. Address M1 through M3 from round 1.
- Implementation: Codex, task 078, 2026-12-26.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:26:47Z
- Review round 1: Claude Code (claude-opus-5-6), general axis, effort 3, reviewed 661f64b42, 2026-12-27.
- Review round 2: Claude Code (claude-opus-5-6), general axis, effort 1, reviewed 3f7e28920, 2026-12-27.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a52357b0-c0c7-494b-8dca-15e051d0d93e, max-turns 200, artifacts verdict.json — 2026-12-26T19:29:06Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:32:27Z

## Spec corrections

- “make the three `Validate` methods internal and remove the default catalog” conflicts with What to do. Task 057’s final disposition for RR-uml-dsls-07 explicitly retains public validation and adds collaborators to the default catalog. Follow that accepted fix.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- The existing InteractionOperator.Break comment already states that the rest of the enclosing operand is replaced and a surrounding loop continues. The UseCases trace correction belongs to RR-uml-dsls-01.
- PK005 walks inherited allowances during validation, before Build can throw for PK002. Skip that walk when nesting is cyclic so the parent traversal can safely omit its visited sets.
- InteractionBuilder still propagates each newly declared message to ancestor operands. Only the test-only path for sharing an existing message was removed.

## Results

Pele tests now distinguish ungated [found] and [lost] endpoints from declared Found and Lost lifelines. Pele now checks callback and operand activation order directly against the sequence model. Removed the duplicate Mermaid sequence writer, its fixtures and the unreachable IN005 rule. Build, Play and public Validate share the same collaborator catalog, preventing false IN008 errors. Interactions and Packages now report errors without empty diagnostics properties or unused severities. UseCases retains its warning support.

### How to validate

- Smoke — Run the three Release test executables below sequentially. Check Pele activation order, public validation with Also, cyclic package parents and Roslyn replay.
- Expect — Nested callbacks stack bars. Seq, strict and par preserve a bar through the reply. Alt and critical restore the entry count before the next operand. A declared collaborator validates, missing targets still fail IN008, and cyclic parents fail PK002 without hanging.
- `./bin/dev build` passed with 296 warnings and 0 errors.
- `./bin/dev --capabilities` lists no test files parameter. The C# files below have no `#if !JARIBU_MULTI` guard. CI runs them as project tests. Local smoke used the compiled projects.
- `tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests` passed 32/32.
  - `pele/activations.cs` passed, including all five operand operators and the callback.
  - `conformance/create.cs` passed.
  - `conformance/destruction.cs` passed.
  - `conformance/operands.cs` passed.
  - `conformance/uses.cs` passed, including default validation of a collaborator.
  - `traces/posting.traces.cs` passed.
  - `examples/operator-coverage.cs` is shared example data exercised by the passing Pele snapshot.
- `tests/timewarp-ramani-packages-tests/bin/Release/net11.0/timewarp-ramani-packages-tests` passed 48/48.
  - `builder/immutability.cs` passed.
  - `conformance/cycles.cs` passed.
  - `conformance/nesting.cs` passed both PK002 cases.
- `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests` passed 20/20.
- `node --check tests/mermaid-parse/parse-mermaid.mjs` passed. After `npm ci --prefix tests/mermaid-parse --no-audit --no-fund --prefer-offline --fetch-retries=1`, `node tests/mermaid-parse/parse-mermaid.mjs tests/timewarp-ramani-tests/generator/snapshots` passed 12/12.
- `ganda repo audit --fix` passed with 46 checks passed, 0 failures and 4 advisories covering build style, another live task, CI token scope and the existing _Imports.cs pattern.

### Fix pass 2 validation

- M1 moved the PK002 prerequisite for PK005 into Design. M2 removed the obsolete Mermaid type reference from the demo comment. M3 restored the found and lost endpoint test in Pele.
- `./bin/dev build` passed with 19 warnings and 0 errors after correcting the new local names.
- `tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests` passed 33/33. The project includes `pele/activations.cs`, which has no standalone guard.
- Smoke — Run `./bin/dev run` and open `/sequences`. Playwright captured [PostJournalEntry](evidence/sequences.png) using the local development certificate with browser certificate checks disabled for this session. Only the favicon returned 404.
- Expect — The diagram renders. In the new test, f runs from [found] to b and g runs from b to [lost]. Found and Lost remain separate actors.
- `ganda repo audit --fix` passed with 46 checks, 0 failures and 4 advisories on build style, task 075, OIDC scope and written paths.

### Review

- Round 1, general reviewer, effort 3: 0 bugs, 1 suggestion and 2 nits open (M1 to M3). The findings are in `review/round-1/`.
- Round 2, general reviewer, effort 1, reviewed 3f7e28920: M1, M2 and M3 are fixed and there are no new findings. Final count: 0 open, 3 fixed, 0 wontfix. Disposition: clean. The record is in `review/round-2/`.
- The restated goal matches the card. Keeping `Validate` public follows task 057's final disposition.
- Downstream follow-up: timewarp-architecture reads the removed `PackageModelDefinition.Diagnostics` in `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs:36`. That line must go when it moves past its current TimeWarp.Ramani.Packages version.
