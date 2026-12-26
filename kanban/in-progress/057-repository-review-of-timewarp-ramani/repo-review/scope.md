# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-ramani
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-ramani/master (branch master)
- Host task: 057 (kanban/to-do/057-repository-review-of-timewarp-ramani)

## Snapshot identity

- Reviewed revision: b4d8a17c88abb3e105c45b5a4ee6b277b936ef22
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/057-repository-review-of-timewarp-ramani
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-ramani/task-057-repository-review-of-timewarp-ramani at 2679c5b3e9008bdb3004859238e6070096c9c92f

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Boundaries

One unit per row, reviewed in this order (risk first). Every tracked product file outside `kanban/`
and `tests/` belongs to exactly one row. Paths are relative to the source checkout. "Code" counts
`.cs` and `.razor` files and their lines.

| Order | Slug | Paths | Code |
|-------|------|-------|------|
| 1 | `machine-emit` | `source/timewarp-ramani-generators/emitters/`; the run-time types the emitted code uses, in `source/timewarp-ramani/`: `machine-*.cs`, `i-*.cs`, `do-activity-*.cs`, `ignored-signal.cs`, `refused-signal.cs`, `invariant-violated.cs`, `history-kind.cs`, `global-usings.cs` | 50 files, 9067 lines |
| 2 | `machine-read` | the rest of `source/timewarp-ramani-generators/`: generator pipeline, `locators/`, `interpreter/`, `models/`, `validation/`, `diagnostics/`, release files | 37 files, 5890 lines |
| 3 | `machine-dsl` | the rest of `source/timewarp-ramani/`: builders, declarations, `uml/`, definition, trace coverage | 41 files, 4981 lines |
| 4 | `class-generator` | `source/timewarp-ramani-classes-generators/`, `source/timewarp-ramani-classes-generators-sources/` | 23 files, 4041 lines |
| 5 | `class-dsl` | `source/timewarp-ramani-classes/` | 64 files, 4941 lines |
| 6 | `hosts` | `source/timewarp-ramani-taratibu/`, `tools/`, `samples/`, `.github/`, root build and config files, `documentation/`, root markdown | 45 files, 3522 lines |
| 7 | `static-readers` | `source/timewarp-ramani-roslyn/`, `source/timewarp-ramani-devtools/` | 39 files, 3454 lines |
| 8 | `uml-dsls` | `source/timewarp-ramani-interactions/`, `source/timewarp-ramani-usecases/`, `source/timewarp-ramani-packages/` | 67 files, 5557 lines |
| 9 | `diagrams` | the five `source/timewarp-ramani*-pele/` projects, `source/timewarp-ramani-blazor/` | 36 files, 3442 lines |

Within `hosts`, read the journal adapter first (persistence and restore), then the release and pack
commands, then samples. Images, `license`, and `.githooks/` may be marked `skipped`.

`class-generator` also ships two files that live in `class-dsl`: `csharp-names.cs` and
`model-types.cs` (`shared-reader.props:12-17`). `class-dsl` owns their review; `class-generator`
reads them as a neighbour.

Neighbours: a reviewer may read the public surface of any project its boundary references, and the
emitted-code snapshots in `tests/`.

## Tests

`tests/` (213 code files, 29095 lines) is not a boundary. Each reviewer reads the tests of its own
boundary as evidence, to confirm or disprove a finding, and records them in `coverage.md` as
`sampled`. Test projects map to boundaries in `inventory.md`.

## Budgets

| Budget | Limit | Reason |
|--------|-------|--------|
| Boundary reviews | 9 | one per row above; the launcher default of 6 would leave three boundaries out |
| Files per boundary reviewer | 70 | product files; the largest rows are many small files. Tests are extra, up to 20 files |
| Challenge rounds | 2 | reference cap |
| Debate iterations each | 3 | launcher default |
| Launcher units per run | 24 | launcher default; the planned units fit |

## Out of scope

- `kanban/`: task history, used only as intent evidence through `ganda why`.
- Code of external packages (`TimeWarp.Pele`, `TimeWarp.Builder`, `TimeWarp.Taratibu`, `TimeWarp.DevTools.Diagrams`, `TimeWarp.Nuru.DevCli`).
- Build, test, and audit runs. Results already recorded in the repository may be cited.

Status: complete
