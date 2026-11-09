# Bump version to 1.0.0-beta.24 for the demo, interactions and class diagram release

## Description

Version-bump PR for the next release. Ships everything merged since v1.0.0-beta.23: the Blazor demo app (015), dark-mode Pele theming in the demo (017), the UML interaction model and sequence-diagram DSL in `TimeWarp.Ramani.Interactions` (018), and the class diagram page plus `ClassDiagram` component (021).

## Checklist

- [x] `<Version>` in `source/Directory.Build.props` set to 1.0.0-beta.24
- [ ] PR merged, master CI green
- [ ] `dev release` cut from master

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)

## Notes

Release flow per tw-release. The class diagram still renders through Pele's state renderer; the `RenderClass` switch waits on Pele 1.0.0-beta.2 (task 023).
