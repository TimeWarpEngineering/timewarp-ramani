# Round 1 — general
**Date:** 2026-11-16
**Scope reviewed:** branch `task/023-bump-pele-and-switch-class-diagrams-to-renderclass` vs merge-base `da3dbb63` (31 files, 796 lines). Product focus: `Directory.Packages.props`, `source/timewarp-ramani-classes-pele/`, `source/timewarp-ramani-pele/ramani-state-diagram.cs`, class-diagram tests and snapshots, glossary, and the recorded `## Results` / `### How to validate`.

## Summary

`Directory.Packages.props` pins `TimeWarp.Pele` `1.0.0-beta.2`. `RamaniClassDiagram.Render` fills a `ClassDb` and calls `PeleRenderer.RenderClass`. `ClassDiagramWriter` no longer emits state statements. `RamaniObjectDiagram.Render` still calls `PeleRenderer.RenderState` and shares the class diagram's font pin. The Arial pin copies every current `RenderOptions` property, including `Monospace`, in both `PinFont` methods. Substring checks and two Verify-style snapshot pairs (`ledger-model`, `roster-model`) cover the new SVG and the `ClassDb` dump.

The association mapping matches the model. End1 is the whole. The filled or hollow diamond is `Type1` on that end. Each role and multiplicity is written at the opposite end (`RelationTitle1` at the start, `RelationTitle2` at the end), which is what `AssociationEnd` documents. The ledger snapshot shows a filled diamond on the JournalEntry side of `id_JournalEntry_JournalLine_3`, `Entry 1` nearer JournalEntry, and `Lines 1..*` nearer JournalLine. The hollow diamond sits on ChartOfAccounts. Generalization triangles sit on Account. Compartment lines stay literal `ClassMember`s so Pele does not reparse signatures.

`## Results` records `./bin/dev build` (0 errors), `./bin/dev test` (759 succeeded, 0 failed), and a clean `ganda repo audit` after the pin-currency fix. `### How to validate` has smoke commands and concrete expectations. Those gates were not re-run. The `[ganda.audit]` holds for `TimeWarp.Builder` and `TimeWarp.SourceGenerators` name the break, the reason, and task 028. The other audit pin bumps are the audit-fix baseline.

No misread between the task and the implementer restatement. No open findings.
