# Snapshot migration when a machine definition changes

**Type:** research
**Size:** S

## Description

Research only, size S. No implementation beyond the version bump in step 4.

Document what Ramani's `Restore` does today when a `MachineSnapshot`'s definition hash doesn't match the current definition, check whether ganda's persisted machines have ever hit that mismatch, and sketch a versioned migrate hook modelled on XState v6's `xstate/persist` versioned snapshots with `migrate`.

The assumption most likely to fail is that this has hurt in practice.

Source: [XState v6 actors vs Ramani eval](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-17-xstate-v6-actors-vs-ramani.md) ([timewarp-intel PR #131](https://github.com/TimeWarpEngineering/timewarp-intel/pull/131)). Busara verdict: option F REWORK (narrowed to snapshot migration only).

Filed 2026-11-17 at Steven's request (via Amina, 8:45 PM Asia/Bangkok). Not launched.

## Scope

1. **Document current `Restore` behaviour.** What happens today when a `MachineSnapshot`'s definition hash doesn't match the current machine definition? Record the observed behaviour (throw, ignore, partial restore, etc.) and where the hash is computed and compared.
2. **Check whether ganda has hit it.** Look at ganda's persisted machines and any restore/mismatch history. Record whether a definition-hash mismatch has ever occurred in practice, and if so, what happened.
3. **Sketch a versioned migrate hook.** Propose a design modelled on XState v6's `xstate/persist` versioned snapshots with `migrate`. Sketch only — types, hook shape, and when it would run. No implementation.

4. **Bump the package version.** Master has shipped breaking changes since v1.0.0-beta.24 (net10.0 dropped everywhere, TimeWarp.Builder 2.x, Roslyn 5.12, trace coverage report) and `dev check-version` reports beta.24 as already released. Set `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.25`. No other code change.

## Pointers

- Restore refusal: `source/timewarp-ramani-generators/emitters/machine-definition-hash.cs` (Purpose/Design regions state that Restore refuses a snapshot whose hash differs and list what the SHA-256 covers). Emitted constant: `machine-emitter.cs` near `DefinitionHash`. Snapshot record: `source/timewarp-ramani/machine-snapshot.cs`. Interface: `i-restorable-machine.cs`.
- Ganda's handling: `timewarp-ganda/source/timewarp-ganda/services/task-signal-log.cs`, `UnderAnotherDefinition` → `Supersede(path, taskId, rows, carry: signal is not WalkRestart)`. Ganda supersedes the journal and replays rows rather than hitting the Restore refusal. Evidence for step 2 is the superseded journal files under task kitchens: count them and note whether carry succeeded.

## Out of scope

- Implementation of a migrate hook or any change to `Restore` behaviour
- XState's experimental inspect, actor system, or other Ramani gaps from the same eval

## Checklist

- [ ] Document current `Restore` behaviour on a `MachineSnapshot` definition-hash mismatch
- [ ] Check whether ganda's persisted machines have ever hit that mismatch, and record the evidence
- [ ] Sketch a versioned migrate hook modelled on `xstate/persist` versioned snapshots with `migrate`
- [ ] Write the findings in Results — no implementation
- [ ] `<Version>` bumped to 1.0.0-beta.25 in `source/Directory.Build.props`

## Session

- Created: 645262 (2026-11-17)

## Notes

- Eval: https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-17-xstate-v6-actors-vs-ramani.md
- Intel PR: https://github.com/TimeWarpEngineering/timewarp-intel/pull/131
- Busara verdict: option F REWORK (snapshot migration only; inspect was dropped because Ramani already has traces, Taratibu journals, and `.Exhaustive()`)
- The assumption most likely to fail is that a definition-hash mismatch has hurt in practice
- Launched 2026-11-24 at Steven's request; version bump folded in (Steven, same message).
