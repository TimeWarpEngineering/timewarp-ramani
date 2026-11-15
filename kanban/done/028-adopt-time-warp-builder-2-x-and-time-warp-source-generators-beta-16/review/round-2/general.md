# Round 2 — general
**Date:** 2026-11-16
**Scope reviewed:** branch `task/028-adopt-time-warp-builder-2-x-and-time-warp-source` vs `master`, including the second-pass generator TFM delta. Product diff plus the kitchen `## Goal (implementer restatement)`, `## Results`, and `### How to validate`. Round 1 files were not edited.

## Summary

Round 1 raised no findings. This round re-read the whole product diff after the generator projects moved from `netstandard2.0` to `net11.0`. The six libraries and `samples/ramani-aot-host` target `net11.0` only. `TimeWarp.Builder` is `2.1.0-beta.1`, the central `Microsoft.CodeAnalysis.CSharp` pin is `5.12.0`, `TimeWarp.SourceGenerators` stays `1.0.0-beta.16`, the task 030 hold and the test `VersionOverride`s are gone, and CI installs only `11.0.x`. Both generator projects target `net11.0`, the `IsExternalInit` polyfills are gone, and the pack `None` items point at `bin/$(Configuration)/net11.0/`. No output-path override sends those DLLs somewhere else. `RS1041` is not in `NoWarn`. The recorded build (0 errors, CM004 plus RS1041 on each generator), test (759 passed), audit (exit 0, no pin holds), `verify-samples`, and `pack` cover that diff. Those gates were not re-run. No product issues.

The restatement's Decision (step 2) still says leave the central Roslyn pin at 4.14.0. The original step 2 says move it to 5.12.0 or later where it is safe, and the diff does that. That misread is already under `## Learnings`. It is not a defect in the change. The added acceptance bullets for the generator TFM match the diff.

## Issues

<!-- None. -->
