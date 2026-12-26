## Session

- Implementation under ganda task work 067 (2026-12-26)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:53:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e3d2bee4-3a4f-4b33-9a7f-eb74a3f1c47a, max-turns 200, artifacts verdict.json — 2026-12-26T22:56:47Z
- Fix pass 2 (2026-12-27) documented CM019 for profile authors (M1) and updated the builder, hierarchy and generator project comments (M2).
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:58:52Z

## Goal (implementer restatement)

Make `Build()` and the class generator apply the same rules
- **RR-class-generator-04:** The class-model rules are written twice, and nothing compares the two.
- **RR-class-dsl-01:** Constructed: an operation that never reaches `Done()` is missing from the definition, but the generator emits it.
- **RR-class-dsl-02:** Constructed: a part that inherits a second composition passes CM002, and then no instance of it can be right.
- **RR-class-dsl-05:** Constructed: a `[StereotypeConstraint]` method that is not public and static is ignored without an error.
- **RR-class-dsl-09:** A class's member names are collected three times, and the three lists differ.
- **First step:** one table of bad models, run through both sides and compared by rule id.
- **Then fix what it shows:**
  - an operation without `Done()`
  - an inherited second composition
  - a `[StereotypeConstraint]` method that is not public and static, reported in the generator only
  - name clashes with inherited members, through one member list on `ClassHierarchy`

- **Fix:** move the rules to shared files that work on a small neutral model, and let each side convert to it. CM012 and CM015 need syntax and stay in the generator. CM017 needs compiled code and stays at run time. As a smaller first step, run one table of bad models through both sides and compare the rule ids.
- **Fix:** let `ClassBuilder` remember its open operation, and throw in `Complete()` when it was never finished. Report the same case as CM010 in the generator. Removing the nested form is the larger alternative: in the org, only tests in this repository use it.
- **Fix:** count compositions over the class and its generals, in both validators.
- **Fix:** report both cases in the generator, which sees every method of the stereotype. The run time would need to keep non-public methods through trimming, so it is the wrong place.
- **Fix:** give `ClassHierarchy` one list of members with their kind and owner, and let CM007 and CM008 read it. This removes roughly 60 lines.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Confirmed the builder dropped unfinished operations while OpenClass closed them, both composition counters used exact names, and the runtime constraint reader enumerated only public static methods. The three runtime member collections included different kinds. The generator now checks constraint declarations as it reads profiles and applied stereotypes, including their generals. CM019 identifies invalid methods without changing runtime reflection or trimming.

The first build exposed a Pele type name collision, resolved by nesting the member record. The reader compilation test now mirrors the new shared source in shared-reader.props. The Roslyn project reports RS2000 for CM019 alongside the other CM descriptors. Its linked release list belongs to the state-machine generator, where adding CM019 caused RS2002.

## Results

The class builder and generator now reject unfinished operations with CM010 and inherited second compositions with CM002. Both use the same member rules for CM007 and CM008, including clashes with inherited invariants and operations. The generator reports CM019 for stereotype constraints that lack public or static modifiers. A table of 15 invalid models compares the generator’s rule IDs with exceptions from the same compiled expressions.

### How to validate

- `./bin/dev build` passed with 0 errors and 210 warnings.
- Smoke with `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-tag Generator Conformance`. All 115 selected tests passed, 111 were outside the filter. Neither edited test file has a standalone `#if !JARIBU_MULTI` guard.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.parity.cs` passed both tests. Expect matching IDs and no emission for the 15 models, plus two generator-only CM019 errors and successful runtime construction for the constraint case.
- `tests/timewarp-ramani-classes-tests/generator/class-model-reader-sources.cs` passed both tests. Expect the shipped reader to compile independently without warnings and expose no public types.
- `ganda repo audit --fix` passed with 48 checks passed and 0 failed. The two advisories cover EnforceCodeStyleInBuild and the unmatched _Imports.cs pattern in .editorconfig.

#### Round 1 fixes

- `./bin/dev build` passed with 141 warnings and 0 errors.
- Smoke check the profile guide and README. Expect CM019 to identify the generator error for missing public or static modifiers. The fix changed documentation and comments only. No test file was edited or named for rerun.
- `ganda repo audit --fix` passed 48 checks with 0 failures and the same two advisories.

### Review disposition

- Outcome: accepted-exceptions after 2 rounds, `general` reviewer (effort 3, then effort 1). No finding is open.
- Fixed: M1 (suggestion, CM019 was undocumented) and M2 (nit, Design regions and a project comment were incomplete).
- Wontfix: M3 (nit). `Build()` and the generator can report different rule ids when a generalization names an undeclared class that also has members. Both still reject the model. The trigger is constructed, and no org model has it.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.
