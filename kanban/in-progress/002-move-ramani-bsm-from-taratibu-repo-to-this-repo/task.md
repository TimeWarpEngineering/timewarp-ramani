# Move Ramani BSM from taratibu repo to this repo

## Description

Relocate the Ramani behavioral state machine (BSM) code from `timewarp-taratibu` into this repo (`timewarp-ramani`), which becomes its home.

Source in taratibu (`/home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-taratibu/master`):

- `source/timewarp-ramani` (runtime: Machine, StateMachineDefinition, builders, UML model under `uml/`)
- `source/timewarp-ramani-generators` (source generator)
- `source/timewarp-ramani-blazor` (state diagram component)
- `source/timewarp-ramani-pele` (graph model / diagram seam)
- `source/timewarp-ramani-taratibu` (IJournal integration; may stay in taratibu since it depends on it, decide during the move)
- `tests/timewarp-ramani-tests`, `tests/timewarp-ramani-pele-tests`, `tests/timewarp-ramani-taratibu-tests`
- `samples/ramani-aot-host`

Preserve git history where practical (`git subtree split` / `git filter-repo`), otherwise copy and note the taratibu commit it was taken from.

## Checklist

- [ ] Decide which projects move (all `timewarp-ramani*` except possibly `-taratibu`) and record the decision in Notes
- [ ] Bring source, tests, and sample into this repo's `source/`, `tests/`, `samples/` layout and add to the solution
- [ ] Fix namespaces, package ids, and csproj references; taratibu-dependent pieces reference the taratibu NuGet package
- [ ] `dev build` and `dev test` green here
- [ ] Coordinate with task 001 (class model DSL spike) so the two do not collide on shared files
- [ ] Follow-up task in taratibu to remove the moved projects and consume the `TimeWarp.Ramani` package instead

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-05)

## Notes

Related taratibu history: kanban/done/060-* (phases 1-5), 063-*, 064-*, 065 (first ramani release bump). Open taratibu tasks 066-001/002/007 and 068 touch ramani files; they should be re-homed here after the move.
