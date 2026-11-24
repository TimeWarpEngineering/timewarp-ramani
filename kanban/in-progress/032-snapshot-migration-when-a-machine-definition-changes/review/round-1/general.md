# Round 1 — general
**Date:** 2026-11-24
**Scope reviewed:** branch `task/032-snapshot-migration-when-a-machine-definition` vs merge-base `master`. Research in `task.md` and the version bump in `source/Directory.Build.props`.

## Summary

The change matches the task. It records what `Restore` does on a definition-hash mismatch, counts ganda's real supersede archives, sketches a versioned migrate hook without implementing it, and sets `<Version>` to `1.0.0-beta.25`. No other product file changes. The implementer restatement matches the original scope. There is no misread.

`Restore(MachineSnapshot, TContext)` throws `MachineDefinitionChangedException` after `ThrowIfStarted` and before the deferred-queue and configuration checks (`machine-emitter.lifecycle.cs` around the emit at lines 143–149, `machine-emitter.orthogonal.cs` around 183–189). `MachineJournal.RestoreAsync` refuses the first row whose hash differs (`machine-journal.cs` lines 160–165). `Restore(TState, TContext)` checks no hash. The hash is SHA-256 of canonical JSON, scheme `ramani-definition/1` (`machine-definition-hash.cs`). Lambdas are hashed as token text; a method group is hashed by name only. The refusal test is `restore.cs` line 163, and the journal refusal is `task-phase-journal.traces.cs`.

Ganda's `Append` supersedes before it restores (`task-signal-log.cs` in timewarp-ganda master, and `task-signal-log.supersede.cs`, 162 lines). `Replay` uses `Restore(TState, …)`. The three stranded merges are the cases in ganda tasks 570 and 578. A read-only recount of the journals (`python3 /tmp/review-032-signals.py`, to check the 14-row carry table) found the same 14 archives, the same hash prefixes, a carried prefix equal to each open epoch (flexbox 156 carried nothing because the live log starts with `WalkRestart`), no refused steps, 12 distinct definition hashes, and no live log with two hashes. The XState persistence page documents `machineVersions().migrateSnapshot` as the worked API and also names a machine-config `migrate`. The sketch follows `migrateSnapshot`. That wording difference does not change the recommendation or the Ramani types.

Recorded gates cover the diff: `./bin/dev build`, `./bin/dev check-version`, and `ganda repo audit` passed, and the write-up says why no test run was required (no `.cs` change). Those gates were not re-run.

## Issues

<!-- None. -->
