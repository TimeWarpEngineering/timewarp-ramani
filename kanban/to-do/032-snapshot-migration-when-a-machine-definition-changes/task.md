# Snapshot migration when a machine definition changes

**Type:** research
**Size:** S

## Description

Research only, size S. No implementation.

Document what Ramani's `Restore` does today when a `MachineSnapshot`'s definition hash doesn't match the current definition, check whether ganda's persisted machines have ever hit that mismatch, and sketch a versioned migrate hook modelled on XState v6's `xstate/persist` versioned snapshots with `migrate`.

The assumption most likely to fail is that this has hurt in practice.

Source: [XState v6 actors vs Ramani eval](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-17-xstate-v6-actors-vs-ramani.md) ([timewarp-intel PR #131](https://github.com/TimeWarpEngineering/timewarp-intel/pull/131)). Busara verdict: option F REWORK (narrowed to snapshot migration only).

Filed 2026-11-17 at Steven's request (via Amina, 8:45 PM Asia/Bangkok). Not launched.

## Scope

1. **Document current `Restore` behaviour.** What happens today when a `MachineSnapshot`'s definition hash doesn't match the current machine definition? Record the observed behaviour (throw, ignore, partial restore, etc.) and where the hash is computed and compared.
2. **Check whether ganda has hit it.** Look at ganda's persisted machines and any restore/mismatch history. Record whether a definition-hash mismatch has ever occurred in practice, and if so, what happened.
3. **Sketch a versioned migrate hook.** Propose a design modelled on XState v6's `xstate/persist` versioned snapshots with `migrate`. Sketch only — types, hook shape, and when it would run. No implementation.

## Out of scope

- Implementation of a migrate hook or any change to `Restore` behaviour
- XState's experimental inspect, actor system, or other Ramani gaps from the same eval

## Checklist

- [ ] Document current `Restore` behaviour on a `MachineSnapshot` definition-hash mismatch
- [ ] Check whether ganda's persisted machines have ever hit that mismatch, and record the evidence
- [ ] Sketch a versioned migrate hook modelled on `xstate/persist` versioned snapshots with `migrate`
- [ ] Write the findings in Results — no implementation

## Session

- Created: 645262 (2026-11-17)

## Notes

- Eval: https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-17-xstate-v6-actors-vs-ramani.md
- Intel PR: https://github.com/TimeWarpEngineering/timewarp-intel/pull/131
- Busara verdict: option F REWORK (snapshot migration only; inspect was dropped because Ramani already has traces, Taratibu journals, and `.Exhaustive()`)
- The assumption most likely to fail is that a definition-hash mismatch has hurt in practice
- Filed only; not launched. Do not start until Steven says so.
