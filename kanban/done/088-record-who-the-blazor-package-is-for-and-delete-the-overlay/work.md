## Session

- Fix pass 3, Codex, task 088 (2026-12-27). Added source output tracking after the Pele availability check for CI run 52007729918.
- Fix pass 2, Codex, task 088 (2026-12-27).

- Implementation: Codex, task 088 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:49:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fbd916e7-ecb2-4e2f-99f1-79f57b8a3334, max-turns 200, artifacts verdict.json — 2026-12-26T20:51:56Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:55:55Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T21:08:35Z

## Goal (implementer restatement)

- The intended user of the Blazor package is written down. The overlay of observed package edges is deleted, unless the search shows that the page of Muundo uses it.
- **RR-diagrams-05:** A machine drawn at run time hides every guard and behavior.
- **RR-diagrams-10:** Evidence gap: only the demo uses the Blazor package, and nothing uses the observed overlay.
- **RR-hosts-10:** The demo writes the same class and page code six times.
- **Either way:** write the intended user in a Design region.
- **Overlay:** delete it, unless Muundo's page will use it.
- **Run-time labels:** if a product draws machines at run time, let the generator emit the label table. If not, remove that path.
- **Demo:** if the package stays, move the repeated page code into `DiagramStage`.
- **Where:** `SPELE/ramani-diagram-options.cs:6-12`; `SPELE/statement-writer.text.cs:168-178`.
- **Fix:** let the generator emit the label table, and make it the default for `DescribeBehavior`. If only the demo needs run-time drawings, the smaller choice is to drop this path (RR-diagrams-10).
- **Where:** `B/`; `SPELE/`; `PPELE/ramani-package-diagram.cs:30-40` and `:50-57`; `PPELE/package-diagram-writer.cs:109-144`; `source/timewarp-ramani-roslyn/readings/package-model-reading.cs:42-46`.
- **Fix:** - Record the intended user of `TimeWarp.Ramani.Blazor` in a Design region. Until there is one, limit work on it to deletions and RR-diagrams-09.
  - Use the overlay or delete it. It would suit the Muundo page in DevTools, because it shows the rules and the broken edges in one drawing.
- **Where:** `samples/ramani-blazor-demo/demo-class-models.cs`, `demo-interactions.cs`, `demo-machines.cs`, `demo-object-models.cs`, `demo-package-models.cs`, `demo-use-case-models.cs`; and the six files in `components/pages/`.
- **Fix:** one generic record for the six classes, and move the shared page code into `DiagramStage`. In the CSS, one shared class on all six diagram components would replace the list of names.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1 requested changes on M1, M2 and M3. Fix pass 2 addressed all three.
- Round 2: Done
- Round 3: Done
## Notes

- Task 079 already replaced the repeated demo records with DemoExample<TDefinition>. All six pages use DiagramStage for selection, caching, errors and the limit toggle, and share the demo-diagram CSS class.
- Searched the local TimeWarp master checkouts for Ramani.Blazor, Ramani.Pele, StateMachineDiagram, RamaniStateDiagram, RamaniPackageDiagram and ToPackageDiagram callers. Muundo registers its own observed graph reader and draws with its own PackageDiagramWriter. DevTools reads machine source. The demo and AOT sample were the only hosts of the delegate-based drawing path.
- Pele takes statements. The generator and Roslyn reader now share the source mapping. Only a machine project referencing the Pele adapter gets the Diagram property. This is a breaking API change for callers passing Definition() or using DescribeBehavior or observed drawing overloads. Generated labels can contain source expressions.
- Reviewed the 12 changed statement snapshots and checked their SVGs as XML before accepting the labeled drawings. The separate hand-labeled review-loop pair is obsolete.

## Results

Blazor authors can embed their compiled machines using the generated Diagram property. Each machine reuses its diagram definition while creating fresh statements for each rendering. The generator preserves source labels for guards and behaviors and replaces the runtime delegate renderer in the demo and AOT sample. Package diagrams now draw declared relationships only. Observed dependencies remain available for conformance checks. Task 079 already supplied the shared demo stage and typed example record.

[ReviewLoopMachine on the demo home page](evidence/page.png)

### Review

- Round 1 (effort 3, roster general) reviewed 16293ea: 1 bug, 1 suggestion and 1 nit open (M1, M2, M3). Fix pass 2 addressed the findings below. Findings are under `review/round-1/`.

- M1 restores escaping coverage with entry and exit lambdas. The test checks exact Pele entities and the original text in the SVG. An initial assertion assumed a single line, so the final check joins XML text across wrapped spans.
- M2 caches the generated definition so a parent render passes the same reference to Blazor. A regression test checks reference identity.
- M3 documents both users of the Pele mapping and renames the former StatementWriter tests to GeneratedDiagram.
- Round 2 (effort 2, roster general) reviewed d32c326. M1, M2 and M3 are fixed. One new nit, M4, is wontfix: the "Emitted surface" list in the Design region of `machine-emitter.cs` omits the Diagram property. The emitted XML summary and the Purpose of `mermaid-emitter.pele.cs` already describe it.
- Round 3 (roster general) reviewed 61e7f1e, the fix for CI run 52007729918. That run failed one test, EditingOneChain_Should_CacheTheOtherSourceOutput, because the Pele check sat between the tracked step and the source output. Fix pass 3 moves the tracking name to the combined value and leaves the test unchanged. No new findings.
- Final counts: 1 bug fixed, 1 suggestion fixed, 1 nit fixed, 1 nit wontfix (M4), 0 open. Disposition: accepted-exceptions, in `review/disposition.md`. Findings are under `review/round-1/` to `review/round-3/`.

### How to validate

- Smoke with `./bin/dev run` at `/`. Select each machine, select ReviewLoopMachine, show the output-limit error and restore the drawing.
- Expect all 11 drawings to render and the restored SVG to include ReviewGuards.FixPassLeft and ReviewActions.LaunchReview. Playwright verified both labels and the 10-character alert. Only favicon.ico returned 404.
- `./bin/dev build` passed on fix pass 3 with 86 warnings and 0 errors.
- `generator/ramani-generator.machine-rules.cs` has no standalone JARIBU_MULTI guard. `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests --filter-class MachineRules_Given_` passed both tests. Editing the first chain produced Modified for its output and Cached for the second.
- The changed test sources have no standalone JARIBU_MULTI guard. CI runs them as projects. Ran the Release test executables sequentially with these filters.
- `adapter/example-diagrams.cs` passed 12 tests with `timewarp-ramani-pele-tests --filter-tag Adapter`.
- `adapter/generated-diagram.cs` passed 12 tests in the same Adapter run, including both mapping snapshots, label escaping and reference identity. Expect 24 Adapter tests to pass in total.
- `adapter/mapping-machines.cs` supplies the generated fixtures for those tests and has no standalone cases.
- `global-usings.cs` supplies XML types for the Adapter tests and has no standalone cases.
- `component/state-machine-diagram.cs` passed 3 tests with `timewarp-ramani-pele-tests --filter-class StateMachineDiagram_Given_`.
- `pele/package-diagram.cs` passed 7 tests with `timewarp-ramani-packages-tests --filter-class RamaniPackageDiagram_Given_`.
- `reader/generator-models.cs` passed 5 tests with `timewarp-ramani-roslyn-tests --filter-class GeneratorModels_Given_`.
- `reader/replayed-models.cs` passed 7 tests with `timewarp-ramani-roslyn-tests --filter-class ReplayedModels_Given_`, including observed conformance.
- `samples/ramani-aot-host/bin/Release/net11.0/ramani-aot-host` passed the 7 traces, state SVG and door checks as a managed build.
- `ganda repo audit --fix` passed 47 checks with 0 failures. The three advisories cover build code style, OIDC permissions and the unmatched _Imports.cs pattern.
