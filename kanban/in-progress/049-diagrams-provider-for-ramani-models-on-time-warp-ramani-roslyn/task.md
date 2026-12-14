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

- [ ] New packable project here (for example `TimeWarp.Ramani.DevTools`) referencing
      `TimeWarp.DevTools.Diagrams` (package) and `TimeWarp.Ramani.Roslyn`; no reference from core
      `TimeWarp.Ramani` to DevTools
- [ ] Readers for state machines and class models through `TimeWarp.Ramani.Roslyn`, drawn with the
      `*.Pele` adapters; Mermaid for state machines
- [ ] Readers for the other kinds `TimeWarp.Ramani.Roslyn` already reads (use cases, interactions,
      object models, declared packages), each its own `DiagramKind`
- [ ] Roslyn readers take a `Compilation`: build one from `SourceFile.SyntaxTree` alone (syntax-only
      reading needs no references), or report back on timewarp-dev-tools if the provider needs the
      solution's real compilation and the contract has to change
- [ ] A non-constant argument or a chain that does not read is a diagnostic, never a throw
- [ ] Tests port the reader behaviour the deleted timewarp-dev-tools tests covered
      (`tests/timewarp-dev-tools-tests/diagram-readers.read.cs` before task 017: state-machine
      interpreter, class-model replay, `Ramani: ` validation diagnostics, element references)
- [ ] Readme names the host call: `devtools.AddDiagrams()` plus this provider's extension

## Depends on

- timewarp-dev-tools 017 merged and `TimeWarp.DevTools.Diagrams` released to the TimeWarp feed
  with the provider contract (the package was not yet on nuget.org at task 017).

## Notes

- Decision record: timewarp-dev-tools `kanban/*/017-rfc-where-dev-tools-viewers-and-cross-repo-adapters-live/rfc/rfc.md`.
- The ganda DevTools host composes this provider with Diagrams (timewarp-ganda task 837).

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dc1dffbd-f0c7-4363-a62c-008de48db3b5, max-turns 500, Blocked — 2026-12-14T10:38:38Z

## Blocked

2026-12-14: Release TimeWarp.DevTools.Diagrams (1.0.0-beta.6 or later, with the IDiagramModelReader provider contract from timewarp-dev-tools task 017) to nuget.org. It is unpublished: the last dev-tools release, v1.0.0-beta.5, predates the Diagrams project. https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

- https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

## Parked

2026-12-14 at implement: Release TimeWarp.DevTools.Diagrams (1.0.0-beta.6 or later, with the IDiagramModelReader provider contract from timewarp-dev-tools task 017) to nuget.org. It is unpublished: the last dev-tools release, v1.0.0-beta.5, predates the Diagrams project. https://github.com/TimeWarpEngineering/timewarp-dev-tools/releases

No failing command output.
