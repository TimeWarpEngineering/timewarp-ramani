## Goal (implementer restatement)

Replace strings with types in the class generator, and delete its unused sort
- **RR-class-generator-05:** A multiplicity stays a string, and five places parse it.
- **RR-class-generator-06:** The emitter sorts classes and guards against cycles for no effect.
- **RR-class-generator-07:** Closed sets of values are held as strings.
- **RR-class-generator-10:** Constructed: pasted conditions and unqualified type names can fail to compile in the generated file.
- **RR-class-generator-11:** Any change that moves a chain re-emits every model, and the readme says otherwise.
- **Multiplicity:** parse it once and keep the bounds, with the original text for messages. Do not make `IsSingle` follow `IsOptional`, because `1` is single but not optional.
- **Types:** keep the descriptor in `DiagnosticInfo`, and use enums for the two kinds.
- **Smaller changes:** delete `Order` and `Visit`, add `global::` to the three run-time names, and correct the caching claim in the readme.
- **Fix:** parse once in the interpreter and store the bounds in the model, with `IsCollection` and `IsOptional` on that type. Keep the original text for messages. This removes about 110 lines here and the consumer's copy.
- **Where:** `G/emitters/class-model-emitter.cs:446-493` (`Order`, `Visit`); the `seen` sets at `:277-354`.
- **Fix:** delete `Order` and `Visit` and emit the classes in model order. Keep one shared walk with one guard.
- **Fix:** keep the descriptor in `DiagnosticInfo`, so the switch goes away and `HasError` reads its severity. The state machine generator already reads severity from its descriptors (`RamaniDiagnostics.SeverityOf`). Use enums for the two kinds, as `ClassModelRecordEmission` does.
- **Fix:** write fully qualified names for the types and static members a condition uses, or report CM010 for a name the generated file cannot see. Add `global::` to the three names.
- **Where:** `S/models/class-model-model.cs` (`LocationInfo` in the model and in each stereotype and member path); `G/class-model-generator.cs:47-60`.
- **Fix:** correct the readme. If the measurement shows a cost, emit from a per-model step that leaves out locations.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

2026-12-27 · Implement task 068 in the claimed worktree after 067.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:16:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a788101e-8733-4b45-bd1d-c9bd6e0973a9, max-turns 200, artifacts verdict.json, disposition.md — 2026-12-26T23:20:27Z

## Review

- Round 1: Done

## Notes

- Checked the review findings against the sources after 067. The reader still had separate multiplicity parsers, two string kinds and an ID switch. The emitter still sorted classes and repeated inheritance walks.
- The runtime defines optional as lower zero and upper one. Both `0` and `0..0` now emit a required value. The old emitter treated only the first spelling as optional.
- The state machine generator links the same diagnostic record, so its ID remains available as a projection of the descriptor. The Roslyn reader replays the original multiplicity text into the public builder.
- The review found no measured cost for location changes. The readme now describes collection and invalidation. The pipeline stays unchanged.
- The first build exposed the shared diagnostic ID dependency and the object diagram reader's association switch. Both consumers now compile.

## Results

The class generator parses multiplicities once and uses their bounds for validation, property types, materialization and operation signatures. It carries diagnostic descriptors and typed association and condition kinds through the reader. Records follow model order and share a guarded inheritance walk. Generated guards qualify accessible names and report CM010 for inaccessible references. Fully qualified runtime types avoid collisions with model classes. The Sources readme explains when moving a chain can trigger emission for every model.

### How to validate

- Smoke with `./bin/dev build`. Passed with 0 errors and 168 warnings.
- Smoke with `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-tag Generator`. All 84 selected tests passed, with 146 outside the filter. The five edited files below have no standalone `#if !JARIBU_MULTI` guard. The compiled harness runs them together and CI runs them in the suite.
- `class-model-generator.diagnostics.cs` — Passed. Expect a child declared first to emit first and invoke inherited invariants through both types.
- `class-model-generator.emit.cs` — Passed. Expect runtime name collisions to compile and CM001 to preserve malformed text.
- `class-model-generator.navigability.cs` — Passed. Expect the extracted unlimited attribute to retain its literal and bounds.
- `class-model-generator.operations.cs` — Passed. Expect imported types and static names to compile, inaccessible names and unavailable extensions to report CM010, and guard execution to preserve operation behavior.
- `class-model-generator.untyped-operations.cs` — Passed. Expect typed signature bounds and distinct single, optional and collection classifications.
- `ganda repo audit --fix` passed with 48 checks passing and no failures. The two advisories concern build code style and the existing unmatched `[_Imports.cs]` pattern in `.editorconfig`.

### Review disposition

- Round 1, effort 3, roster general (claude-opus-5-6). Reviewed e9146481505f1b1ac81cd52448301b7815df6228.
- Final counts: 0 bugs, 0 suggestions, 4 nits. 0 open, 0 fixed, 4 wontfix.
- Disposition: accepted-exceptions. M1 to M4 are constructed triggers in `QualifyCondition`. No org model hits them.
- M2 narrows the CM010 claim above: an unavailable extension is reported only when its receiver binds before generation. `m.Count.Allowed()` still fails in the generated file.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.
