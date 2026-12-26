## Goal (implementer restatement)

Fix four run-time defects in restore, history, cancellation and shutdown
- **Restore:** complete the pump when a machine is restored into its final state.
- **Deep history:** always emit the `IsComposite` guard. This is right under either answer to question 5.
- **Host token:** dispose its registration in `Complete` and `Fail`.
- **Failed pump:** cancel the running activities, because nothing else can stop them.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

- M1 — Test host-token release in Complete and Fail.
- M2 — Document cancellation and unwinding after pump failure in the mailbox, generated summary, snapshot and host guide.

## Session

- Implementation on 2026-12-27 in the task 072 claim worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:35:37Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2d67f2b2-740c-447f-82ed-f6db9c442fa9, max-turns 80, artifacts verdict.json — 2026-12-26T23:37:54Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:43:08Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The current generator already rolls back failed dispatches. The unwaited failure handler aborts all activity slots after rollback, including any restarted activity. The existing abort path tracks unwinding and schedules cancellation callbacks off the pump. Waited failures still reach the caller and leave the activity running. The mailbox disposes the host registration before publishing success or failure. M1 now checks the original registration after each shutdown path. Adding both cases to do-activity.cs triggered TWA0038 at 519 lines, so they live in machine-mailbox.cs. M2 updates the mailbox design, host guide, generated summary and oracle-run snapshot.

## Results

Restoring a final state now completes the pump for both state and snapshot restores. Deep history retains the last leaf when an exit sees a composite, including on machines without invariants. Completion and failure release the host cancellation registration. A failed pump cancels outstanding activities and tracks their shutdown through WhenIdleAsync.

### How to validate

Smoke — Keep the host token live while completing one mailbox and failing another. Restore a final state by enum and snapshot. Send a throwing signal during an activity with Send and SendAsync on separate machines. Inspect the ReviewLoop snapshot for the deep-history guard.

Expect — Both original registrations are already removed when Unregister runs. Both restores complete. Send faults Completion and the activity unwinds by idle. SendAsync faults only its caller and leaves the activity running. Deep history stores only leaves.

- `./bin/dev build` passed with 45 warnings and 0 errors on the final fix build.
- These files have no `#if !JARIBU_MULTI` guard. CI runs them as part of the suite. Local checks ran serially with `runner=tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests`.
- `uml-conformance/machine-mailbox.cs` — `$runner --filter-class MachineMailbox_Given_` passed 2/2.
- `uml-conformance/do-activity.cs` — `$runner --filter-class DoActivity_Given_` passed 29/29.
- `generator/ramani-generator.emit.cs` — `$runner --filter-class RamaniGeneratorTests.Emit_Given_` passed 23/23 including both updated snapshots.
- `uml-conformance/history.cs` — `$runner --filter-class RamaniUmlConformance.History_Given_` passed 14/14 in the initial implementation.
- `ganda repo audit --fix` passed with 47 checks passed, 0 failures and 3 warnings.

### Review

- Fix pass addressed M1 and M2.

- Round 1 (effort 1, `general`): no behavior defect found. 0 bugs, 1 suggestion open (M1, no test for the host-token release), 1 nit open (M2, idle and failure text is out of date). A fix pass was requested. See `review/round-1/`.
- Round 2 (effort 2, `general`, delta `5b2a6e1..33e9dfb`): M1 and M2 are fixed and there are no new findings. See `review/round-2/`.
- Final counts: 0 open. Fixed: 0 bugs, 1 suggestion, 1 nit. Wontfix: 0.
- Disposition: `clean`.
