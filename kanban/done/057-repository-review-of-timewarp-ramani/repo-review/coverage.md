# Coverage

Paths for each boundary are in `scope.md`. Each boundary unit replaces its own row, splitting it by path
where the status differs.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| project manifests, build props, solution, CI workflow | inventory | examined | read for the edge set; not reviewed for defects |
| `machine-emit` product files | machine-emit | examined | read all 50 files; no code was run |
| `machine-read` product files | machine-read | examined | read all 37 code files, the project file and the analyzer release files; no code was run |
| `machine-dsl` product files | machine-dsl | examined | read all 41 code files and the project file; no code was run |
| `class-generator` product files | class-generator | examined | read all 23 code files, both project files, `shared-reader.props` and the package readme; no code was run |
| `class-dsl` product files | class-dsl | examined | read all 64 code files and the project file; no code was run |
| `hosts` product files, except the rows below | hosts | examined | read the journal adapter, dev CLI, workflow, samples, root files and documentation; no code was run |
| `.editorconfig`, `.gitignore`, `.githooks/` | hosts | sampled | read the last 60 lines, the first 60 lines, and two hook scripts |
| `license`, image files | hosts | skipped | no code |
| `static-readers` product files | static-readers | examined | read all 39 code files, both project files and both package readmes; no code was run |
| `uml-dsls` product files | uml-dsls | examined | read all 67 code files and the three project files; no code was run |
| `diagrams` product files | diagrams | examined | read all 36 code files and the six project files; no code was run and no diagram was drawn |
| `tests/timewarp-ramani-tests/` for `machine-emit` | machine-emit | sampled | read parts of 5 test files and 2 emitted-code snapshots, listed in the boundary file; the rest only searched by grep |
| `tests/timewarp-ramani-tests/generator/` for `machine-read` | machine-read | sampled | read 3 submachine diagnostic files in part or whole and parts of 5 others, listed in the boundary file; the rest only searched by name or grep |
| `tests/timewarp-ramani-tests/` for `machine-dsl` | machine-dsl | sampled | read the 4 coverage test files in full and parts of 4 others, listed in the boundary file; the rest only searched by grep |
| `tests/timewarp-ramani-classes-tests/` for `class-generator` | class-generator | sampled | read 4 generator test files and the 5 example models in full, and part of the profiles file, listed in the boundary file; the rest only searched by name or grep |
| `tests/timewarp-ramani-classes-tests/` for `class-dsl` | class-dsl | sampled | read 4 test files and 5 example files in full and parts of 3 others, listed in the boundary file; the rest only searched by name or grep |
| `tests/timewarp-ramani-taratibu-tests/` for `hosts` | hosts | sampled | read 4 journal test files in full, listed in the boundary file; the rest only searched by name or grep |
| `tests/timewarp-ramani-roslyn-tests/`, `tests/timewarp-ramani-devtools-tests/` for `static-readers` | static-readers | sampled | read all reader tests (one of them in part), one support file and the three fixture files, listed in the boundary file; the other support file and the project files were not read |
| `tests/timewarp-ramani-interactions-tests/`, `tests/timewarp-ramani-usecases-tests/`, `tests/timewarp-ramani-packages-tests/` for `uml-dsls` | uml-dsls | sampled | read most of the conformance, trace, example and mermaid files, listed in the boundary file; the rest only searched by name or grep |
| `tests/timewarp-ramani-pele-tests/`, and the `pele/` folders of the class, interaction, use case and package tests, for `diagrams` | diagrams | sampled | read the adapter tests, one component test and most of the `pele/` folders in full, listed in the boundary file; the rest only searched, and the committed SVG files were not opened |
| the rest of `tests/` | all | skipped | not read by any boundary; each boundary sampled its own tests |

## Challenge round 1

Challenge round 1 re-read the cited lines of the 102 open findings. It did not open new paths and did not mark any unexamined or skipped area examined.

## Challenge round 2

This session did not re-read the cited lines. It is grok-4.7, the model that revised the eleven findings, so it recorded independence `unavailable` in `challenge/round-2/unavailable.md` and did not mark any area examined.

## Challenge round 2, completed 2026-12-26

gpt-6.3-astra re-read the cited lines of the eleven findings that round 1 revised (`challenge/round-2/rr-*.md`). This replaces the `unavailable` record above. No new area was examined.

## Disposition

The disposition session read cited lines again for part of the findings, as listed in `disposition.md` under Method. No area changes status, and coverage stays partial.
