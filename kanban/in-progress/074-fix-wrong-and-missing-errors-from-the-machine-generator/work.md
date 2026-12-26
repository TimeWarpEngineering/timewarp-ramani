## Session

- Implementation: Codex task-work 074 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:51:05Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3aa2a061-e356-4657-a19a-592edb31360b, max-turns 120, artifacts verdict.json — 2026-12-26T18:53:44Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:56:06Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:03:54Z
- Conflict: ci found origin/master (8e0315fe1) conflicting in source/timewarp-ramani/transition-builder.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-26T19:00:04Z

## Goal (implementer restatement)

Fix wrong and missing errors from the machine generator
- **RR-machine-read-01:** A submachine chain that cannot be read causes false SM017 errors on the machine that contains it.
- **RR-machine-read-03:** Constructed: the behavior check accepts code the generator cannot copy, and rejects one legal pattern.
- **RR-machine-read-04:** Constructed: `.On<InvariantViolated>()` is a violation handler at run time and a dead row in generated code.
- **RR-machine-read-08:** Documentation drift: Design regions describe earlier versions of the code.
- **RR-machine-read-09:** Evidence gap: a violation row that can never fire is not reported.
- **RR-machine-dsl-08:** Constructed: `.OnViolation().ExitVia(name)` is accepted, and it can never work.
- **RR-machine-emit-03:** An inactive submachine's history is lost on restore.
- **False errors:** skip the point and context checks when the submachine already has an error.
- **Behavior check:** fix the four cases in RR-machine-read-03. Exempt only the member path being matched, so a real capture inside a subpattern is still found.
- **Violation rows:**
  - Set `IsViolation` for `.On<InvariantViolated>()`.
  - Refuse an exit point on violation and fault rows, in `Build()` too.
  - Warn about a violation row that can never fire.
- **Submachine history:** report SM025, because a restore loses it.
- **Comments:** correct them, and delete the id lists that go out of date.
- Reject a method group whose symbol is `IsAsync` and returns void.
- Check `SimpleNameSyntax` instead of `IdentifierNameSyntax`.
- Report SM012 for file-local types.
- Treat a name inside a subpattern as a member of the matched object.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Round 1 M1–M3. Clarify history scope, stopped reads and the SM032 warning in the Design comments.
- Round 1 M4. Require a generated source for the nested invariant case.

## Results

The generator now skips point and context checks against a failed child, rejects history inside submachines with SM025, and distinguishes extended property paths from captures. It reports SM012 for async void method groups and file-local references. Both violation spellings generate the same handler. SM032 warns once per source when no invariant can reach it. The generator and runtime builder reject exit points on violation and fault rows. Updated the design comments and added regression coverage for all seven findings.

### How to validate

- Smoke with `./bin/dev build`. Passed with 0 errors and 118 warnings. The warnings in edited files concern pre-existing using directives.
- The test command has no files parameter and none of the four edited files has a standalone `#if !JARIBU_MULTI` guard. CI runs them in the shared project. Locally, set `runner=tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` and run these classes sequentially.
- `builder/state-machine-builder.phase4.cs` — `"$runner" --filter-class RamaniBuilderTests.Phase4_Given_` passed 15/15.
- `generator/ramani-generator.diagnostics.cs` — `"$runner" --filter-class RamaniGeneratorTests.Diagnostics_Given_` passed 18/18.
- `generator/ramani-generator.phase4-diagnostics.cs` — `"$runner" --filter-class RamaniGeneratorTests.Phase4Diagnostics_Given_` passed 19/19.
- `generator/ramani-generator.submachine-diagnostics.scope.cs` — `"$runner" --filter-class RamaniGeneratorTests.SubmachineDiagnostics_Given_` passed 26/26.
- Expect SM022 without secondary point or context errors for an unreadable child, SM025 for either history kind inside a child, and successful generation for shallow history over a child. Expect legal property patterns to compile, invalid behaviors to suppress emission, both violation forms to emit identical code, and a dead handler to warn without preventing generation. ExitVia on either special row must produce SM023 and throw at Done().
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (build-code-style, pull-request-id-token, written-paths).

### Round 1 fixes

- M1–M3. Documented which history is allowed, when callers must check diagnostics, and why SM032 is a warning. M2 also accounts for the null model returned by MachineChainLocator when TState is not a concrete enum (SM012).
- M4. The nested invariant case now requires exactly one generated source, so skipped emission fails the test.
- `./bin/dev build` passed with 119 warnings and 0 errors. The final edit after the build clarified the TState comment.
- `generator/ramani-generator.phase4-diagnostics.cs` has no standalone guard. `"$runner" --filter-class RamaniGeneratorTests.Phase4Diagnostics_Given_` passed 19/19. Expect a nested invariant to allow emission without SM032.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (build-code-style, pull-request-id-token, written-paths).

### CI conflict resolution

Merged origin/master (a9eec5c, including 8e0315fe1) into the task branch. Done() now inspects the draft's ExitPoint target for violation and fault rows, preserving the shared draft's other checks.

- Smoke with `./bin/dev build`. Passed with 125 warnings and 0 errors.
- These six files have no standalone guard. CI runs them in the shared project. Ran the following filters sequentially using the runner above.
- `builder/state-machine-builder.phase4.cs` — `"$runner" --filter-class RamaniBuilderTests.Phase4_Given_` passed 15/15.
- `generator/ramani-generator.phase4-diagnostics.cs` — `"$runner" --filter-class RamaniGeneratorTests.Phase4Diagnostics_Given_` passed 19/19.
- `builder/state-machine-builder.submachine.cs` — `"$runner" --filter-class RamaniBuilderTests.Submachine_Given_` passed 10/10.
- `uml-conformance/transition.cs` — `"$runner" --filter-class RamaniUmlConformance.Transition_Given_` passed 5/5.
- `uml-conformance/branching.cs` — `"$runner" --filter-class RamaniUmlConformance.Branching_Given_` passed 15/15.
- `uml-conformance/submachine.cs` — `"$runner" --filter-class RamaniUmlConformance.Submachine_Given_` passed 19/19.
- Expect ordinary exits to dispatch, violation and fault exits to throw at Done() and report SM023 during generation, and duplicate targets, guards and effects to fail.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (build-code-style, pull-request-id-token, written-paths).

### Review disposition

- Clean after 3 rounds, one `general` reviewer. Round 3 reviewed the merge of origin/master and found nothing new.
- Fixed: 2 suggestions (M1, M2) and 2 nits (M3, M4). No bugs, no `wontfix`, 0 open.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
