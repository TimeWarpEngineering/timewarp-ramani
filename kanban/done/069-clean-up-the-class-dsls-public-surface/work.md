## Session

- Fix pass 2 (2026-12-27) — Cover OM004 prefix handling, verify the class test project and clarify relationship configuration (M2–M4).
- Implementation: Codex task 069 (2026-12-26)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:34:46Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:37:00Z
- Conflict: verify found origin/master (87049c9be) conflicting in source/timewarp-ramani-classes/object-model-builder.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-26T23:34:50Z
- Review round 1: reviewer-claude (model claude-opus-5-6), effort 2, roster general, commit 24d8fb322 (2026-12-27)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f0bb5164-857a-45ae-b76c-212b6e510bf4, max-turns 120, artifacts verdict.json — 2026-12-26T23:39:49Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:43:46Z
- Review round 2: reviewer-claude (model claude-opus-5-6), effort 2, roster general, commit 0ba38b2cb (2026-12-27)

## Goal (implementer restatement)

Clean up the class DSL's public surface
- **RR-class-dsl-03:** Constructed: an invariant that reads a back-reference is checked against incomplete data.
- **RR-class-dsl-04:** Constructed: object models compare types by simple name.
- **RR-class-dsl-06:** A broken invariant is an `Error` that does not reject the model.
- **RR-class-dsl-08:** Six association overloads exist only for older callers.
- **RR-class-dsl-10:** Six builders repeat the same `Apply` method.
- **RR-class-dsl-11:** Some public members and one check have no use.
- **RR-class-dsl-12:** Documentation drift: three Design regions do not match the code.
- **RR-class-generator-09:** Constructed: some arguments are read by position when the compiler binds them by name or type.
- **Overloads:** delete the six old association overloads and the seven-argument rule. After that, look up arguments by name first, then by position.
- **OM009:** make it a `Warning`, and delete its special case.
- **Unused members:** delete `InstanceName` and `IsConstrained`, and make the validators internal. The test project then needs `InternalsVisibleTo`. Keep the three `Multiplicity` members and `Metaclass.Operation`.
- **Smaller changes:**
  - Use one internal helper for the repeated `Apply` code.
  - Use `ModelTypes.Bare` for the `global::System.` prefix.
  - State the back-reference limit in the validator Design and the glossary.
  - Correct the Design texts.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M2, M3, M4
- Round 2: Done
## Notes

Verify fix — Integrated origin/master at 87049c9be. Both builders use BuildErrors.ThrowIfAny. The helper now filters by severity alone because OM009 is a warning.

Task 068 was merged before this claim. The review still described the overloads and the seven-argument fallback. With those overloads removed, every positional seventh lambda configures the first end. Callers that apply a stereotype to the relationship itself must use `configure:`. The public relationship builder is now `StereotypeBuilder`.

The card limits OM004 to prefix normalization. Runtime type identity is still name-based. A shell still exposes empty collections, so an invariant cannot reliably count links through a back-reference.

## Results

The class generator now reads named arguments before positional arguments even when generated records prevent binding. The three association methods each have one signature, and builders share stereotype storage and completion checks. OM009 is a warning, so structural errors alone reject an object model. OM004 accepts a DateOnly value for `global::System.DateOnly` and rejects a string. The validators are internal, unused API members and an unreachable shell check are gone, and the glossary describes the back-reference limit.

### How to validate

- Smoke — Build the solution and exercise the class generator, profile, operation and ledger cases in CI. Check a reordered attribute, a positional first-end lambda after a typed operation, and a named association configuration.
- Expect — The generator retains the attribute name and type, disables only the first navigation, and attaches Owned to the association. An unbalanced ledger still materializes with one OM009 warning.
- `./bin/dev build` passed with 194 warnings and zero errors after correcting helper visibility and a local name.
- `tests/timewarp-ramani-classes-tests/conformance/operations.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/examples/roles-model.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.navigability.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.profiles.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/objects/ledger-objects.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/operations/journal-entry-post.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `tests/timewarp-ramani-classes-tests/profiles/property-configure.cs` has no `#if !JARIBU_MULTI` guard. CI runs it with the test project.
- `ganda repo audit --fix` passed 48 checks with zero failures. Advisories covered build code style and the unmatched `_Imports.cs` pattern in `.editorconfig`.

#### Verify fix

- Smoke — Build two unknown classifiers and an unbalanced ledger.
- Expect — Both classifier errors appear on separate lines in validator order. The ledger builds with one OM009 warning.
- `./bin/dev build` passed with 236 warnings and zero errors.
- `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-tag Objects Conformance` passed 85 tests with 148 skipped by the filter. These files lack the standalone `#if !JARIBU_MULTI` guard and also run in CI.
- `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/composition.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/generalization.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/inherited-members.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/multiplicity.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/operations.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/profiles.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/conformance/untyped-operations.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/classifier-conformance.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/grants-objects.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/ledger-objects.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/link-conformance.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/object-builder.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/roster-materialize.cs` passed in the filtered run.
- `tests/timewarp-ramani-classes-tests/objects/slot-conformance.cs` passed in the filtered run.
- `ganda repo audit --fix` passed 48 checks with zero failures and two warnings (build-code-style and written-paths).

#### Round 1 fixes (M2–M4)

- Smoke — Run the class test project without a filter. Supply a DateOnly and then a date string to a `global::System.DateOnly` slot. Compare the positional seventh lambda with the documented `configure:` example.
- Expect — The date materializes unchanged with no diagnostics. The string fails with OM004. The positional lambda configures the first end and `configure:` applies the stereotype to the relationship. Generalization takes its lambda after two strings.
- `./bin/dev build` passed with 165 warnings and zero errors.
- `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests` passed all 234 tests with zero failures and zero skips, including Generator, Profiles and Operations. These files have no standalone `#if !JARIBU_MULTI` guard and run with the project in CI.
- `tests/timewarp-ramani-classes-tests/objects/slot-conformance.cs` passed, including GloballyQualifiedDateOnly_Should_AcceptADateAndRejectAString.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.navigability.cs` passed, including ReorderedArgumentsAndPositionalFirstEnd_Should_MatchTheBuilder.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.profiles.cs` passed.
- `tests/timewarp-ramani-classes-tests/profiles/property-configure.cs` passed.
- `tests/timewarp-ramani-classes-tests/operations/journal-entry-post.cs` passed.
- `ganda repo audit --fix` reported 47 passed, zero failed and three warnings (build-code-style, kanban-landed for the active task 072 walk, and written-paths).

### Review

- Round 1 (effort 2, roster general) reviewed 24d8fb322 and left M2, M3 and M4 open. Round 2 (same effort and roster) reviewed the fix pass at 0ba38b2cb and raised nothing new.
- Disposition: accepted-exceptions. Zero findings are open.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 1 |

- M1 (nit, wontfix, constructed trigger): OM004 now rejects a correct value for an attribute typed with a nested System namespace, such as `System.Net.IPAddress`. No org model declares one. Decided by the reviewer.
- M2 (suggestion, fixed): `slot-conformance.cs` now covers a `global::System.DateOnly` slot with a correct and a wrong value.
- M3 (suggestion, fixed): the record now has an unfiltered run of the class test project, 234 passed.
- M4 (nit, fixed): the interpreter Design region and `documentation/class-model-profiles.md` now give the right lambda positions.
- Findings: `review/round-1/merged.md` and `review/round-2/merged.md`. Framework: `review/review-framework.md`.
