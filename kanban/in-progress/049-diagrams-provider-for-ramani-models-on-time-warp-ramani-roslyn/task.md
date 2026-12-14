# Diagrams provider for Ramani models on TimeWarp.Ramani.Roslyn

## Description

timewarp-dev-tools task 017 (RFC: where DevTools viewers and cross-repo adapters live) decided
placement rule 1A and Diagrams option 2E: the DevTools platform references no domain package, and
each domain ships its own DevTools viewer or provider. `TimeWarp.DevTools.Diagrams` kept only the
generic viewport and a provider contract. Its Ramani readers (state machines and class models, about
1,650 lines that duplicated what `TimeWarp.Ramani.Roslyn` already reads) were deleted there.

This task ships the Ramani provider in this repository, built on `TimeWarp.Ramani.Roslyn`, so a
DevTools host that adds Diagrams and this provider draws the repository's Ramani models again.

The provider contract (timewarp-dev-tools `source/timewarp-dev-tools-diagrams`, package
`TimeWarp.DevTools.Diagrams`):

- `IDiagramModelReader`: `DiagramKind DiagramKind`, `string Marker` (plain-text hint such as
  `Machine.Named`; a file without it is not parsed), `IEnumerable<ModelReading> Read(SourceFile)`.
  `SourceFile` gives `FilePath`, `RelativePath`, `Text`, and a preview-language `SyntaxTree`.
- `DiagramKind` is an open record `new DiagramKind(slug, title, order)`. The provider declares its
  kinds. The old slugs and titles keep entry ids stable: `state-machine` "State Machines",
  `class-model` "Class Models", then `use-case`, `interaction`, `object-model`, `declared-package`.
  Muundo's observed package diagram takes order 0, so use orders from 10 up.
- `ModelReading(DiagramKind, Name, Line, Svg, Mermaid, Diagnostics, Elements)`. A reading with an
  error diagnostic has no Svg; the catalog then keeps the last good drawing, dimmed. Elements maps
  an SVG `data-id` (a state, a class) to `DiagramReferences.Format(relativePath, line, name)`.
- Register with `services.AddDiagramModelReader<TReader>()`. Expose one extension the host calls.

## Goal (implementer restatement)

Ship a packable `TimeWarp.Ramani.DevTools` project in this repository that implements the
`TimeWarp.DevTools.Diagrams` provider contract (`IDiagramModelReader`, `DiagramKind`, `ModelReading`)
on top of `TimeWarp.Ramani.Roslyn`, so a DevTools host that calls `devtools.AddDiagrams()` plus this
provider's one extension draws Ramani models again.

Acceptance:

- The new project references the `TimeWarp.DevTools.Diagrams` package and `TimeWarp.Ramani.Roslyn`;
  core `TimeWarp.Ramani` gains no DevTools reference.
- Readers exist for state machines (SVG via Pele plus Mermaid) and class models, and for use cases,
  interactions, object models, and declared packages. Each declares its own `DiagramKind` with the old
  slugs and titles (`state-machine` "State Machines", `class-model` "Class Models", ...) at orders 10 and up.
- Each reader builds a syntax-only `Compilation` from `SourceFile.SyntaxTree`. A non-constant argument
  or an unreadable chain becomes a diagnostic (no Svg), never an exception.
- `ModelReading.Elements` map SVG `data-id`s to `DiagramReferences.Format(relativePath, line, name)`.
- Tests port the deleted timewarp-dev-tools reader tests: state-machine interpreter, class-model replay,
  `Ramani: ` validation diagnostics, element references.
- The readme names the host call.

## Checklist

- [x] New packable project here (for example `TimeWarp.Ramani.DevTools`) referencing
      `TimeWarp.DevTools.Diagrams` (package) and `TimeWarp.Ramani.Roslyn`; no reference from core
      `TimeWarp.Ramani` to DevTools
- [x] Readers for state machines and class models through `TimeWarp.Ramani.Roslyn`, drawn with the
      `*.Pele` adapters; Mermaid for state machines
- [x] Readers for the other kinds `TimeWarp.Ramani.Roslyn` already reads (use cases, interactions,
      object models, declared packages), each its own `DiagramKind`
- [x] Roslyn readers take a `Compilation`: build one from `SourceFile.SyntaxTree` alone (syntax-only
      reading needs no references), or report back on timewarp-dev-tools if the provider needs the
      solution's real compilation and the contract has to change
- [x] A non-constant argument or a chain that does not read is a diagnostic, never a throw
- [x] Tests port the reader behaviour the deleted timewarp-dev-tools tests covered
      (`tests/timewarp-dev-tools-tests/diagram-readers.read.cs` before task 017: state-machine
      interpreter, class-model replay, `Ramani: ` validation diagnostics, element references)
- [x] Readme names the host call: `devtools.AddDiagrams()` plus this provider's extension

## Depends on

- timewarp-dev-tools 017 merged and `TimeWarp.DevTools.Diagrams` released to the TimeWarp feed
  with the provider contract (the package was not yet on nuget.org at task 017).

## Review

- Round 1: Done

## Notes

- Decision record: timewarp-dev-tools `kanban/*/017-rfc-where-dev-tools-viewers-and-cross-repo-adapters-live/rfc/rfc.md`.
- The ganda DevTools host composes this provider with Diagrams (timewarp-ganda task 837).

## Results

Adds `TimeWarp.Ramani.DevTools`, the Ramani provider for the TimeWarp DevTools Diagrams plugin (timewarp-dev-tools
RFC 017, rule 1A / Diagrams 2E). A host calls `devtools.AddDiagrams().AddRamaniDiagrams()`, and the Diagrams page
again lists and draws the repository's state machines, class models, use cases, interactions, object models and
declared packages. Six `IDiagramModelReader`s, one per kind, each declare their own `DiagramKind` with the old slugs
and titles (`state-machine` "State Machines", `class-model` "Class Models", `use-case`, `interaction`,
`object-model`, `declared-package`) at orders 10 to 60. Each reader builds a one-file `Compilation` from
`SourceFile.SyntaxTree` (framework plus Ramani assemblies as references, Ramani namespaces as global usings) and reads
it with `TimeWarp.Ramani.Roslyn`, so a model reads with the build's own SM/CM/UC/IA/PK rules. The provider contract
did not need to change: when a name inside a `Machine.Named` chain does not bind because it lives in another file, the
provider stubs it from syntax (the `TState` name becomes an enum of the `TState.X` members the file writes, other
missing types become empty `ISignal` classes). Diagnostics keep the compiler's `CSxxxx:` text and prefix Ramani's
rules with `Ramani: `; any error means no Svg, so the page keeps the last good drawing dimmed. A `...Build()` chain
whose root does not bind is still listed, with the compiler errors and a `Ramani:` error, instead of vanishing.
`ModelReading.Elements` maps each drawn `data-id` to `DiagramReferences.Format(path, line, name)` for its declaring
call. Supporting changes: `StateMachineReading.ToMermaid()` (public, in `TimeWarp.Ramani.Roslyn`) for Copy Mermaid;
`TimeWarp.DevTools.Diagrams` 1.0.0-beta.6 pinned in `Directory.Packages.props`; the new id and its external
dependency added to `PublicPackagePublish`; version bumped to 1.0.0-beta.32; readme, provider readme, Roslyn readme,
glossary and releasing guide updated. Core `TimeWarp.Ramani` takes no DevTools reference. No UI file changed, so no
screenshots.

The earlier Blocked/Parked note is resolved: `TimeWarp.DevTools.Diagrams` 1.0.0-beta.6 is on nuget.org (released
2026-12-14 10:41Z).

### How to validate

Gates run on this tree:

- `./bin/dev build`: succeeded, 0 errors, no warnings in the new projects.
- `tests/timewarp-ramani-devtools-tests` (new project; not standalone runfiles, `JARIBU_MULTI` is set in the csproj,
  so it was run as the built test host `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests`):
  17 passed, 0 failed. Files: `reader/diagram-readers.cs` (15 tests), `reader/provider-registration.cs` (2 tests).
- `tests/timewarp-ramani-roslyn-tests` (edited `reader/generator-models.cs` for `ToMermaid`; same note, run as the
  built test host): 20 passed, 0 failed.
- `./bin/dev pack` (after `dotnet run --file tools/dev-cli/dev.cs -- self-install`, because `PublicPackagePublish` changed): succeeded; 15 packages at 1.0.0-beta.32 pass `AssertPublicNupkg`, including `TimeWarp.Ramani.DevTools` (depends on `TimeWarp.DevTools.Diagrams` 1.0.0-beta.6, `TimeWarp.Ramani`, `TimeWarp.Ramani.Roslyn`).
- `./bin/dev deps check`: not available in this repository's dev CLI (`./bin/dev --capabilities` lists no `deps`).

Smoke: in a TimeWarp DevTools host (for example the timewarp-ganda DevTools host, task 837) reference
`TimeWarp.Ramani.DevTools` and call
`webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddDiagrams().AddRamaniDiagrams());`, then open the
Diagrams page on a repository with Ramani models (this one works).

Expect: the sidebar shows "State Machines", "Class Models", "Use Cases", "Interactions", "Object Models" and
"Declared Packages" groups after any order-0 group; each model draws; clicking a state or class copies
`path:line — Name`; Copy Mermaid is offered for state machines; breaking a chain (for example a `GoTo` to an
undeclared state) dims the drawing under a `Ramani: SM...` diagnostic instead of removing it.

### Review

Round 1, effort 3, roster general only. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation. The goal restatement matches the original task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dc1dffbd-f0c7-4363-a62c-008de48db3b5, max-turns 500, Blocked — 2026-12-14T10:38:38Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 79b3320c-30ab-425a-a302-84fc13f705bd, max-turns 500, Done — 2026-12-14T11:20:34Z
- Review oracle: general reviewer, grok session 01a27448-7c9f-7272-ac0f-2f3b1071a8a7, effort 3, turn cap 200 (2026-12-14)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27448-7c9f-7272-ac0f-2f3b1071a8a7, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-14T11:33:23Z

## Blocked

2026-12-14: Release TimeWarp.DevTools.Diagrams (1.0.0-beta.6 or later, with the IDiagramModelReader provider contract from timewarp-dev-tools task 017) to nuget.org. It is unpublished: the last dev-tools release, v1.0.0-beta.5, predates the Diagrams project. https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

- https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

## Parked

2026-12-14 at implement: Release TimeWarp.DevTools.Diagrams (1.0.0-beta.6 or later, with the IDiagramModelReader provider contract from timewarp-dev-tools task 017) to nuget.org. It is unpublished: the last dev-tools release, v1.0.0-beta.5, predates the Diagrams project. https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

No failing command output.
