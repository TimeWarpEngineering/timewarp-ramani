# Ship the class-model reader as a source package with a record-emission opt-out

## Description

Let generators outside Ramani read a class model with Ramani's own interpreter, and let such a
generator own a model's code (architecture task 580, Decisions 2.1 = 2B and 2.3 = (a)).

Source: timewarp-architecture task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

## Requirements

- A `TimeWarp.Ramani.Classes.Generators.Sources` source package (contentFiles, `internal`)
  holding the locator, interpreter, equatable model and applied stereotypes. Ramani's own generator
  consumes it the same way, so there is one interpreter. Ramani already links `csharp-names.cs`
  and `model-types.cs` this way.
- `.Records(RecordEmission.Off)` on the chain turns off Ramani's record emission for that model,
  read syntactically before anything is emitted. A test proves no second type is emitted.
- Untyped operations (G4) are **not** in this task (Steven, Q2 (a)); they come with the later
  operations-in-the-model evaluation.

## Goal (implementer restatement)

Another generator (the architecture domain and EF generators, task 580) must be able to read a
Ramani class model with exactly the interpreter Ramani uses, and must be able to take over a
model's code so Ramani does not also emit records for it.

Acceptance criteria:

1. A new packable project `TimeWarp.Ramani.Classes.Generators.Sources` ships the reader as C#
   source under `contentFiles/cs/any/...` with `buildAction="Compile"`: the chain locator, the
   interpreter, the equatable model (applied stereotypes included), the diagnostics descriptors
   and the validators the interpreter depends on, plus the linked `csharp-names.cs` and
   `model-types.cs`. Every type stays `internal`. Each file carries its own `using` directives,
   so it compiles in a consumer generator that has no matching global usings.
   (Revised while implementing: the org analyzer TW0007 requires usings in `global-usings.cs`, so
   the package ships its own `global-usings.cs` instead of per-file usings. A repeated global
   using in the consumer is not a diagnostic.)
2. Ramani's own `ClassModelGenerator` compiles those same files by linking them from the Sources
   project (no second copy), so there is one interpreter. The generator's own project keeps only
   the entry point and the emitters.
3. `ClassModelBuilder.Records(RecordEmission)` exists at run time (`RecordEmission.On` default,
   `Off`), and `ClassModelDefinition.RecordEmission` reports it.
4. The interpreter reads `.Records(RecordEmission.Off)` from the chain syntax into the equatable
   model. The generator checks it before it emits anything for that model: no record and no
   enumeration is emitted, while the model's CM diagnostics are still reported. A non-constant
   argument is CM010.
5. A generator driver test proves that a model with `.Records(RecordEmission.Off)` emits no
   source, and that a hand-written type of the same name compiles with no duplicate (no second
   type). A runtime test covers `Records` on the definition.
6. Package docs (the Sources package readme, linked from the root readme) explain how a consumer generator references the package and calls the locator,
   interpreter and resolver, and how `.Records(RecordEmission.Off)` hands a model to it.
7. Untyped operations (G4) are out of scope.

## Checklist

- [x] Source package with the shared reader; Ramani's generator consumes it
- [x] `.Records(RecordEmission.Off)` with a no-emission test
- [x] Package docs for a consumer generator

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f94575b4-d66e-450f-97f5-803a152cade0, max-turns 500, Done — 2026-12-09T03:35:16Z
- Review round 1: grok session 01a258de-aff3-7b13-a803-e78c8535cba3 (2026-12-09), effort 3, roster general. Open findings M1 and M2. Disposition waits on the fix pass.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a258de-aff3-7b13-a803-e78c8535cba3, max-turns 200, artifacts general.md, merged.md — 2026-12-09T03:46:32Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7464717d-a8e5-43cb-80d1-1812d820d8de, max-turns 500, Done — 2026-12-09T03:49:00Z
- Review round 2: grok session 01a258eb-44ed-7793-843c-44db850a202f (2026-12-09), effort 1, roster general. M1 and M2 fixed. No new findings. Disposition clean.

## Depends on

- 042

## Results

`TimeWarp.Ramani.Classes.Generators.Sources` is a new source-only package (contentFiles,
`buildAction="Compile"`, every type `internal`) that ships Ramani's class-model reader: the chain
locator, the interpreter, the equatable model with applied stereotypes and tags, a new
`ClassModelResolver` (one-chain-per-type and validation, moved out of the generator), the
validators, the diagnostic descriptors, `csharp-names.cs`, `model-types.cs` and a
`global-usings.cs`. The reader files moved from `timewarp-ramani-classes-generators` to
`source/timewarp-ramani-classes-generators-sources/`. One item list, `shared-reader.props`, feeds
both the package's contentFiles and `ClassModelGenerator`'s compile items, so Ramani's generator
compiles exactly the shipped source and there is one interpreter. `ClassModelBuilder.Records(RecordEmission)`
(`On` by default, `Off`) and `ClassModelDefinition.RecordEmission` are new public API in
`TimeWarp.Ramani.Classes`. The interpreter reads `.Records(...)` from the chain's constant into
`ClassModelModel.ClassModelRecordEmission`, and the generator's source output skips an `Off` model
before calling the emitter, while its CM diagnostics are still reported. A non-constant argument
is CM010. The package readme is the consumer-generator guide, linked from the root readme with a
package-table row (GitHub Packages only). Untyped operations (G4) are not in this change.

Gates:

- `./bin/dev build`: passed (0 errors).
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator.record-emission.cs`: 6 tests passed (`RecordsOff_Should_EmitNoSecondType` and the others).
- `tests/timewarp-ramani-classes-tests/generator/class-model-reader-sources.cs`: 2 tests passed (shipped source compiles alone with no warnings; no public type).
- `tests/timewarp-ramani-classes-tests/builder/record-emission.cs`: 4 tests passed. They check the builder and the run-time `ClassModelDefinition.RecordEmission`. The proof that no second type is emitted is the driver test `RecordsOff_Should_EmitNoSecondType`.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator-driver.cs` (edited: `FindRepoRoot` made internal): covered by the same run.
- These files are not standalone runfiles (no `#if !JARIBU_MULTI` guard), so `./bin/dev test <file>` does not apply. They ran with `dotnet test --project tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj`: 204 passed, 0 failed (the whole classes project, not the full suite).
- `./bin/dev deps check`: not applicable (no package reference edited; the dev CLI has no such command).
- `./bin/dev pack`: packed set verified, `TimeWarp.Ramani.Classes.Generators.Sources.1.0.0-beta.27.nupkg` included, with 22 `contentFiles/cs/any/TimeWarp.Ramani.Classes.Generators.Sources/...` entries, all `buildAction="Compile"`.
- Consumer check (manual, outside the repo): a throwaway generator project with `TreatWarningsAsErrors`, `ImplicitUsings` off and a `PackageReference` to the packed nupkg (isolated NuGet cache) used `ClassModelChainLocator`, `ClassModelResolver` and `ClassModelRecordEmission` and built with no warnings.

Fix pass (review round 1):

- M1: `class-model-diagnostics.cs` now carries `#pragma warning disable RS2008` with its reason, so a consumer generator that compiles the shipped file with `Microsoft.CodeAnalysis.Analyzers` gets no RS2008. The `RS2008` NoWarn left `timewarp-ramani-classes-generators.csproj`, so Ramani's generator build (which references `Microsoft.CodeAnalysis.Analyzers`) is the in-repo check that the file's own suppression covers every CM descriptor. `.timewarp/suppression-baseline.json` moves the RS2008 entry from that csproj to the shipped file (no net rise).
- M2: the `record-emission.cs` design comment and the Results line above no longer claim the build proves no second type; they cite `RecordsOff_Should_EmitNoSecondType`.
- `./bin/dev build`: passed (0 errors, no RS2008 in the output).
- `tests/timewarp-ramani-classes-tests/builder/record-emission.cs` and `tests/timewarp-ramani-classes-tests/generator/class-model-reader-sources.cs` (covers the shipped diagnostics file): not standalone runfiles, ran with `dotnet test --project tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj`: 204 passed, 0 failed.
- Consumer check (manual, `/tmp`, removed after): a net11.0 project with `ImplicitUsings` on, `TreatWarningsAsErrors`, `Microsoft.CodeAnalysis.CSharp` 5.12.0 and the shipped reader files built with 0 warnings and 0 errors. The same project with the pragma line removed failed with 16 RS2008 errors (CM001 to CM016).

Review disposition: clean after 2 rounds. Roster general (round 1 effort 3, round 2 effort 1). Final counts: bug 1 fixed (M1), suggestion 1 fixed (M2), 0 open, 0 wontfix. Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

1. `./bin/dev build`
2. `dotnet test --project tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj`
3. `./bin/dev pack`, then `unzip -l artifacts/packages/TimeWarp.Ramani.Classes.Generators.Sources.*.nupkg`

Expect:

1. The build succeeds. `ClassModelGenerator` compiles the reader through `shared-reader.props`
   (no reader file left under `source/timewarp-ramani-classes-generators` besides the emitters).
2. 204 tests pass, including `RecordsOff_Should_EmitNoSecondType` (no generated source, one
   hand-written `Domain.Role`, no compile error), `RecordsOn_Should_EmitTheSecondTypeThatOffSuppresses`
   (the same input with records on does not compile), `ShippedSource_Should_CompileWithoutTheGenerator`
   and `ShippedTypes_Should_AllBeInternal`.
3. The nupkg has no `lib/` and lists the locator, interpreter, models, resolver, validators,
   `global-usings.cs`, `validators/csharp-names.cs` and `validators/model-types.cs` under
   `contentFiles/cs/any/TimeWarp.Ramani.Classes.Generators.Sources/`, plus `readme.md`.
4. The step 1 build output has no RS2008 warning, although `timewarp-ramani-classes-generators.csproj`
   no longer suppresses RS2008: the shipped `class-model-diagnostics.cs` suppresses it itself.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
