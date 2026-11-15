# Round 1 — general
**Date:** 2026-11-16
**Scope reviewed:** branch `task/028-adopt-time-warp-builder-2-x-and-time-warp-source` vs `master`, product diff only (pins, TFMs, CI, holds), plus the kitchen `## Goal (implementer restatement)`, `## Results`, and `### How to validate`.

## Summary

The change drops `net10.0` from the six libraries that still multi-targeted and from `samples/ramani-aot-host`, pins `TimeWarp.Builder` at 2.1.0-beta.1, moves the central `Microsoft.CodeAnalysis.CSharp` pin from 4.14.0 to 5.12.0, removes the two test `VersionOverride`s and the task 030 `package-pin-currency.hold`, and stops CI from installing the 10.0.x runtime. That matches the original steps. `TimeWarp.SourceGenerators` stays at 1.0.0-beta.16. The cached 2.1.0-beta.1 package contains only `lib/net11.0`, and its 1.1.0 predecessor still has `lib/net10.0` and `lib/net11.0`, so the TFM drop is the restore fix the task describes. Recorded gates cover the diff: `./bin/dev build` (0 errors, CM004 from the conformance fixture), `./bin/dev test` (759 passed), `ganda repo audit` (exit 0, `package-pin-currency` with no holds), plus `./bin/dev verify-samples` and `./bin/dev pack`. Those gates were not re-run. No product issues.

The restatement's Decision (step 2) said to leave the central Roslyn pin at 4.14.0. The original step 2 says to move it to 5.12.0 or later where it is safe, and the diff does that. That mismatch is a misread, recorded under `## Learnings`, and it is not a defect in the change.

## Issues

<!-- None. -->
