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

- [x] Document current `Restore` behaviour on a `MachineSnapshot` definition-hash mismatch
- [x] Check whether ganda's persisted machines have ever hit that mismatch, and record the evidence
- [x] Sketch a versioned migrate hook modelled on `xstate/persist` versioned snapshots with `migrate`
- [x] Write the findings in Results — no implementation
- [x] `<Version>` bumped to 1.0.0-beta.25 in `source/Directory.Build.props`

## Goal (implementer restatement)

Find out whether Ramani needs a snapshot migration feature, without building one.

1. Write down what `Restore` does today when a snapshot's definition hash is not the running
   machine's hash, and where that hash is computed and compared.
2. Look at ganda's real signal logs and count the times a definition change hit a stored log.
   Say what happened each time, and whether the walk's position carried over.
3. Sketch, on paper only, a versioned migrate hook in the style of XState v6 `xstate/persist`:
   the types, the hook's shape, and when it runs.
4. Set `<Version>` to `1.0.0-beta.25` in `source/Directory.Build.props`. No other product change.

Acceptance: the findings are in `## Results`, each claim has evidence (a file path, a count, a
task id), the version is bumped, and build, version check and `ganda repo audit` pass.

## Session

- Created: 645262 (2026-11-17)
- 2026-11-24 implement oracle (`ganda task work`): research done, version bumped.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6e6cfaa0-a1fa-4dbe-b533-e940ee0938ff, max-turns 500, Done — 2026-11-24T13:47:54Z
- Review oracle round 1: grok (vendor xai, model grok-4.7), body tw-implementation-review, effort 2, roster general, turn cap 120 (session uncapped; no --max-turns flag), session 01a20dd0-4de4-7f83-bc5c-e0e1fd764fa0, disposition clean — 2026-11-24
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a20dd0-4de4-7f83-bc5c-e0e1fd764fa0, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-11-24T13:59:58Z

## Results

### 1. What `Restore` does today on a hash mismatch

It throws, before it changes anything. It does not migrate and it does not fall back to the
initial state.

- **Where the hash is computed.** `MachineDefinitionHash.Compute`
  (`source/timewarp-ramani-generators/emitters/machine-definition-hash.cs`) is a SHA-256 of a
  canonical JSON form of the generator's model, with scheme `ramani-definition/1`. It covers
  the machine name, state and context type names, every state, transition, pseudostate,
  refusal, region and submachine (with the submachine's own hash). Lambda bodies are hashed as
  their token sequence, so any token change in a guard or an effect changes the hash. A
  method-group behavior is hashed by name only, and declaration order is part of the hash.
- **Where it is emitted.** `MachineEmitter` writes `public const string DefinitionHash = "…"`
  (`machine-emitter.cs`, around line 273). `IRestorableMachine<TContext>.DefinitionHash` is an
  explicit implementation over that constant.
- **Where it is compared.**
  - `Restore(MachineSnapshot, TContext)`: `machine-emitter.lifecycle.cs` (around line 144), and
    `machine-emitter.orthogonal.cs` (around line 184) for machines with regions. It runs
    `ThrowIfStarted`, then compares hashes ordinally. On a mismatch it throws
    `MachineDefinitionChangedException(MachineName, snapshot.DefinitionHash, DefinitionHash)`.
    That runs before the deferred-queue checks and the configuration checks.
  - `MachineJournal<TContext>.RestoreAsync` (`source/timewarp-ramani-taratibu/machine-journal.cs`,
    around line 160): this checks every journal row, not only the last one. The first row under
    another hash throws the same exception with `StepNumber` set. A mixed history is refused
    too.
- **The exception.** `MachineDefinitionChangedException` derives from `InvalidOperationException`
  and carries `MachineName`, `StoredHash`, `CurrentHash` and `StepNumber`. Its message ends
  "Restore refuses; it does not migrate."
- **A path with no check.** `Restore(TState, TContext)`, the state overload, takes no snapshot
  and checks no hash. Ganda's `Replay` uses it.
- **Test coverage.** `tests/timewarp-ramani-tests/uml-conformance/restore.cs` (line 163) asserts
  the refusal. `tests/timewarp-ramani-taratibu-tests/journal/task-phase-journal.traces.cs`
  covers the journal refusal.

A snapshot with the same hash but a configuration that is not valid (a removed state, for
example) cannot happen through the hash path. Any state change changes the hash.
`MachineConfigurationNotValidException` is for corrupt or hand-made snapshots.

### 2. Has ganda hit it? Yes. It hurt three times, and ganda fixed it on its side.

The assumption most likely to fail was "this has hurt in practice". **It held, but only until
2026-11-09.** It has not hurt since.

**Before ganda task 570: three real failures.** `TaskSignalLog.Append` threw
`MachineDefinitionChangedException` when a log row's hash was not the installed `TaskMachine`'s
hash. Every failure followed the same steps. A walk parked at `human-merge`. The installed ganda
was rebuilt with a changed `TaskMachine`. Then `ganda pr merge --task-id` merged the PR on
GitHub and threw at the next signal append.

| Repo / task | Date | Effect |
|---|---|---|
| timewarp-source-generators 029 (PR #42) | 2026-11-08 | PR merged; `kanban-done`, `land-done` and `gc` never ran; claim worktree left on disk |
| timewarp-amuru 139 (PR #133) | 2026-11-08 | same |
| timewarp-amuru 141 (PR #137) | 2026-11-09 | same; the operator ran `ganda kanban done` by hand |

Sources: ganda `kanban/done/570-signal-log-definition-change-blocks-pr-merge-cleanup/task.md`
(repro and error text) and `kanban/done/578-resume-a-task-walk-after-the-installed-ganda-definition-changes/task.md`.
`--restart` did not help, because it appends `WalkRestart` to the same file and threw too.

**Ganda's fix (task 570, PR #472; task 578 for the operator line).**
`task-signal-log.supersede.cs` checks the hashes in `Append`, before it calls `Restore`. When
any row is under another hash, `Supersede` does three things:

1. It renames the log to `signals.superseded-{stamp}.journal.json`.
2. It starts a fresh file.
3. It carries the open epoch. That is the `WalkNodeDone` chain after the last `WalkRestart`,
   sent again from `WalkWorking` on a recorder under the new definition. Refused steps are
   skipped.

A `WalkRestart` carries nothing. `ganda pr merge` prints "Installed ganda changed: … Archived as
… and the walk carried over." Ganda never calls the hash-checking `Restore(MachineSnapshot, …)`
with a foreign hash. `Append` restores the recorder from the live machine's hash, and `Replay`
uses `Restore(TState, …)`. So the Ramani refusal is never reached.

**Evidence on disk (counted 2026-11-24, this machine):**

- Logs in origin-home `.timewarp/signals/`, the location before ganda task 699: 1,068 signal
  logs (377 empty), plus 377 `walk-holder` lock files that are not journals. 24 repos.
  `~/.timewarp/ganda/walks/` (since task 699): 107 logs.
- Superseded archives: **14**, all in origin-home `.timewarp/signals/`. None under `walks/`.
  The dates run from 2026-11-10 to 2026-11-20, across 8 repos.
- Live logs with more than one definition hash: **0**. Every supersede left a clean
  single-hash file.
- Distinct `TaskMachine` definition hashes seen across all logs: **12**. Between 2026-11-09
  and 2026-11-20 the hash changed about once a day.
- **Carry outcome: 14 of 14 correct.** For 13 archives, the live log starts with exactly the
  open epoch's `WalkNodeDone` rows (4 to 26 rows each), and the new file has 0 refused
  steps. The 14th, timewarp-flexbox 156, was superseded by a `WalkRestart`. It carried 0 rows
  by design and its live log starts `WalkRestart, ClaimTask, …`.

| Archive (repo.task) | Archive hash | Open-epoch `WalkNodeDone` | Carried | Live hash |
|---|---|---|---|---|
| architecture 486 | ffaa6a48 | 4 | 4 | 769238e8 |
| ganda 574 | ffaa6a48 | 10 | 10 | 769238e8 |
| ganda 584 | ffaa6a48 | 23 | 23 | 769238e8 |
| ganda 587 | 769238e8 | 3 | 3 | ed27d727 |
| ganda 601 | 994644e8 | 10 | 10 | 4a3ce072 |
| jaribu 061 | ed27d727 | 20 | 20 | 4a3ce072 |
| flexbox 156 | ed27d727 | 3 | 0 (`WalkRestart`, by design) | 4a3ce072 |
| financial 006 | ed27d727 | 20 | 20 | 4a3ce072 |
| crunchit 055 | ed27d727 | 16 | 16 | 4a3ce072 |
| state 154 | ed27d727 | 20 | 20 | 4a3ce072 |
| ganda 663 | 4a3ce072 | 12 | 12 | 58672585 |
| ganda 662 | 4a3ce072 | 12 | 12 | 58672585 |
| pele 045 | 4a3ce072 | 4 | 4 | 58672585 |
| ganda 699 | 58672585 | 26 | 26 | 3189aba5 |

- A binary change is not a definition change. timewarp-nuru 501's walk log (2026-11-21) prints
  "Installed ganda changed during this walk", but the hash did not change and nothing was
  superseded.
- Ganda is the only consumer that persists Ramani snapshots or journals. I searched every
  `*/*/master/source` under `~/worktrees/github.com` for `MachineJournal<`,
  `new MachineSnapshot(` and `MachineDefinitionChangedException`. Only
  `timewarp-ganda/.../task-signal-log.cs` matched.

**What this means for Ramani.** The mismatch is common: 12 definitions in two weeks, 14
supersedes. But the one consumer already migrates. It does not transform the snapshot. It
re-sends the position-bearing signals under the new definition, an event-sourced migration.
That has carried the position every time since 2026-11-09. A snapshot-transform hook in Ramani
would not have prevented the three failures any better than the host fix did. Ganda keys its
recovery on signals, not on state names, so it would not use the hook either.

### 3. Sketch: a versioned migrate hook (paper only, nothing implemented)

**XState v6 reference** (stately.ai/docs/xstate/v6/persistence, read 2026-11-24):

- A persisted snapshot carries `machine: { id, version }`. `version` is declared on the machine
  config.
- Migration is a version-keyed map, `machineVersions(...).migrateSnapshot(snapshot, { to: '2',
  migrations: { '1': async s => ({ ...s, context: … }) } })`. Each step maps a snapshot to a
  snapshot. A `'*'` key catches any snapshot with no exact match. No match throws.
- `restoreActor` validates the shape (state value exists, children and timers well-formed) and
  returns an `'error'` snapshot rather than throwing.
- The docs disagree about a `migrate` key in the machine config. Only `migrateSnapshot` is
  documented.

**Why Ramani cannot key on the hash.** The hash changes on any token edit in any guard or
effect lambda: 12 hashes in two weeks for one machine. A migration map keyed by hash would
need an entry per edit. XState keys on an author-declared version for the same reason. Ramani
needs the same split. The **hash** answers "is this the same definition?". A **version** answers
"is this snapshot's shape still one I understand?".

**Types.**

```csharp
// Author-declared, on the chain. Covered by the hash (a version bump is a definition change).
Machine.Named<TaskState, TaskContext>("task").Version(3) …

// Snapshot gains the version it was taken under. null = taken before versions existed (v0).
public sealed record MachineSnapshot(string DefinitionHash, MachineConfiguration Configuration)
{
  public IReadOnlyList<ISignal> Deferred { get; init; } = [];
  public int? DefinitionVersion { get; init; }
}

// One step: a snapshot taken under version `From` becomes one valid for From + 1.
public delegate MachineSnapshot MachineSnapshotMigration(MachineSnapshot snapshot);

// Host-supplied, not on the builder chain, so a migration lambda does not change the hash and
// a host can add a step for an old build without regenerating the machine.
public sealed class MachineSnapshotMigrations
{
  public MachineSnapshotMigrations Step(int from, MachineSnapshotMigration migration);
  public MachineSnapshotMigrations Fallback(Func<MachineSnapshot, int, MachineSnapshot> any); // XState '*'
}

// Helpers for the common edits, so a migration does not hand-build configurations.
MachineConfiguration.RenameState(string from, string to);
MachineConfiguration.MapLeaf(string from, string to);   // removed leaf → its replacement
```

**When it runs.** It runs in a new overload `Restore(MachineSnapshot, TContext,
MachineSnapshotMigrations)` and in `MachineJournalOptions.Migrations`. The existing
`Restore(snapshot, context)` keeps today's refusal.

1. Hash equal → restore as today. No migration runs.
2. Hash differs, version equal → the author says the change keeps the shape (an edited guard
   body, an added transition). Rebind the hash and go to the configuration and deferred checks.
   `MachineConfigurationNotValidException` still catches a state that is gone.
3. Hash differs, stored version is lower → apply `Step(v)` for v = stored … current − 1, in
   order. Use `Fallback` where a step is missing. If no step and no fallback exists, throw
   `MachineDefinitionChangedException`, as today, with the versions added to the message. Then
   stamp the current hash and version, and run the configuration and deferred checks.
4. Stored version is higher than the running version → refuse. That is a snapshot from a newer
   build.
5. Journal (`MachineJournal.RestoreAsync`): migrate only the last row's snapshot. The older rows
   stay as written. The next appended row is under the new hash, so a journal can hold rows
   under several hashes from then on, and the per-row check becomes "the last row is current
   after migration". The other option is ganda's: start a new epoch file, as Supersede does. A
   real implementation has to choose one of the two.

No behavior runs during a migration. That matches today's Restore rule (UML 14.2.3.4.5: a
restored state is not entered).

**The other shape (closer to what is in use): an epoch policy in `TimeWarp.Ramani.Taratibu`.**
Lift ganda's Supersede into the journal adapter as
`MachineJournalOptions.OnDefinitionChanged = DefinitionChangePolicy.Refuse` (the default) or
`DefinitionChangePolicy.Supersede(archive, carry: Func<IReadOnlyList<MachineJournalRow>,
IEnumerable<ISignal>>, from: TState)`. This is an event-sourced migration: archive the old
epoch, start a new one from a named state, and send the carried signals again under the new
definition. Ganda could then replace most of `task-signal-log.supersede.cs` (162 lines).

### Recommendation

Do not build the snapshot-transform hook now.

- The pain was real: three stranded merges on 2026-11-08 and 2026-11-09.
- Ganda fixed it at the host with an event-sourced carry. That carry has a 14-for-14 record and
  no failure since.
- No other repo persists Ramani snapshots.

If a second consumer appears, file the epoch policy first, because that is the pattern in use.
Add the versioned snapshot transform when a consumer must restore a configuration from a
snapshot alone, with no signal history to replay. We are the primary consumer, and no consumer
needs that today.

Follow-up (not filed; for Steven's call): "Lift ganda's signal-log Supersede into
`TimeWarp.Ramani.Taratibu` as an opt-in `DefinitionChangePolicy`". File it only when a second
journal consumer exists.

### 4. Version bump

`source/Directory.Build.props`: `<Version>` changed from `1.0.0-beta.24` to `1.0.0-beta.25`.
No other product change.

### How to validate

- **Smoke:** `grep -n '<Version>' source/Directory.Build.props` and `./bin/dev check-version`.
  - **Expect:** `1.0.0-beta.25`, and "Version in source is new — safe to release".
- **Smoke (research evidence):** `find ~/worktrees -name '*superseded-*.journal.json' | wc -l`.
  - **Expect:** 14 or more. The 14 archives above are from 2026-11-10 to 2026-11-20, and later
    definition changes add more.
  - Each archive's live sibling `….journal.json` holds only one definition hash.

### Gates

- `./bin/dev build`: passed, 0 errors (3 warnings that were already there: RS1041, CM004).
- `./bin/dev check-version`: passed. Source `1.0.0-beta.25` is one prerelease ahead of NuGet
  `1.0.0-beta.24`.
- Test files: none added or edited, and no production `.cs` changed. The only product change
  is the version property, which no test covers. The test that covers the refusal documented
  in step 1, `tests/timewarp-ramani-tests/uml-conformance/restore.cs`, is not a standalone
  runfile (no `#if !JARIBU_MULTI` guard), so CI runs it.
- `ganda repo audit`: the first run passed with 1 advisory warning, `vscode-window-icon`
  (`.vscode/settings.json` missing). `ganda repo audit --fix` wrote the ignored
  `.vscode/settings.json` and changed no tracked file. The audit that ran after the fix (inside
  `--fix`) reported "Repository passes all audit checks": 45 passed, 0 failed, 1 skipped.

### Review

Round 1, 2026-11-24. Roster: general. Effort 2. Turn cap 120 (session uncapped; no `--max-turns` flag). Session `01a20dd0-4de4-7f83-bc5c-e0e1fd764fa0`.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

Disposition: **clean**. No findings. The implementer restatement matches the original task, so there is no misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Eval: https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-17-xstate-v6-actors-vs-ramani.md
- Intel PR: https://github.com/TimeWarpEngineering/timewarp-intel/pull/131
- Busara verdict: option F REWORK (snapshot migration only; inspect was dropped because Ramani already has traces, Taratibu journals, and `.Exhaustive()`)
- The assumption most likely to fail is that a definition-hash mismatch has hurt in practice
- Launched 2026-11-24 at Steven's request; version bump folded in (Steven, same message).
