## Session

- Implementation: 3101775 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:18:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 77632e26-c140-43f4-a589-1ef6f1270060, max-turns 200, artifacts verdict.json — 2026-12-26T20:22:01Z

## Goal (implementer restatement)

- Go back to the configuration before a step that fails, and share the pump code
- When a step fails, the machine goes back to the configuration it had before the step.
- **RR-x-01:** After a failed step, a machine can report a configuration that its own `Restore` refuses, and the journal stores it.
- **RR-machine-emit-01:** An orthogonal machine loses a region when a transition effect throws.
- **RR-machine-emit-05:** Evidence gap: a failing released signal takes the caller's own signal with it.
- **RR-machine-emit-07:** The run-to-completion pump is emitted by two parallel copies.
- **If yes:** put the starting configuration back when a step fails.
  - Restart a do-activity that the exit stopped.
  - Keep queued signals that did not come from the failed step.
- **Last step, either way:** share the pump code that does not depend on the machine's shape.
- **Done when:** for flat, composite and orthogonal machines, a test fails a step, sends an ignored signal, and restores from the reported configuration.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6

## Notes

The current emitters still moved State to the parent, cleared orthogonal slots before effects and cleared the pool on failure. Restore checks the full path and the journal writes the reported configuration. Fixing the emitter keeps those checks intact. The decision selects the rollback branch of the spec.

Rollback covers machine configuration and history. Effects on the context and external systems remain visible. A released signal that already began its effect stays consumed. The original exception carries the released signal in Data["ReleasedSignal"]. Older queued sends drain on the next pump call.

## Results

Generated machines now restore the configuration from the start of a failed step, including history and all active regions. They restart cancelled activities without replaying entry behaviors and preserve earlier queued sends. Flat, composite and orthogonal machines share the same pump and failure handling.

### How to validate

- Smoke — fail an effect in each shape, send an ignored signal, then restore a new machine from that step. Fail a released signal in front of a caller and fail an exit after activity cancellation.
- Expect — the restored configuration equals the one before failure, the waiting caller runs once on the next drain and the cancelled activity gets a fresh token.
- `./bin/dev build` passed with 91 warnings and zero errors.
- The changed C# test files lack the `#if !JARIBU_MULTI` guard. CI runs them together. Local filtered runs used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` from the build.
- `--filter-tag Machine Uml` passed 372 tests, with 219 excluded by tag. Covered files under tests/timewarp-ramani-tests follow.
  - `machine/failed-step.cs` passed all three restore cases and activity restart.
  - `uml-conformance/deferral.cs` passed release failure and caller retention checks.
  - `uml-conformance/nest-log-machine.cs` compiled and exercised the history exit.
  - `uml-conformance/orthogonal-log-machines.cs` compiled and exercised second-region failure.
  - `uml-conformance/do-activity-log-machines.cs` compiled and exercised cancellation before an effect.
- `--filter-class Emit_Given_` passed all 23 generator tests including the eight updated snapshots.
- `ganda repo audit --fix` passed 47 checks with zero failures and three advisory warnings (build-code-style, pull-request-id-token, written-paths for _Imports.cs).
