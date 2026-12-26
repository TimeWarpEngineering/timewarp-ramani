# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 4c4717c96575c36a01db86d2498b8a438b415464..43c5d16700801a1f8a4bee47d384737698d3fd1b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full source and test diff, the eight changed snapshots, the task card, the original review finding for the Design regions, and the recorded results. No findings.

Generated code: the Waiter field, its completion, and the try/catch that faults it are emitted only when HasDoActivities is true. The clear-only catch in EmitCatchClearFinally is reached only from the start and send paths of machines without a run-to-completion pump, and a do-activity always selects the pump. The orthogonal emitter can drop the waiter entirely because the validator (SM026) refuses a do-activity beside orthogonal regions. AbortStep still returns released deferred signals to the deferred queue before it clears the pool. In the snapshots only the Oracle machine keeps a waiter, and its argument order matches the new record.

Builders: the closed TransitionTarget covers all seven target forms. The build switch resolves each one as before, and the cross-region check still applies to external, local and history targets only. Duplicate target, guard and effect messages keep their wording. The violation-handler check still refuses internal, local, choice and junction targets and still allows ExitVia; the 'is A or B or C' pattern binds as one pattern under the &&.

Mailbox: removing the step counter leaves consumer hand-over and failure handling unchanged. The Oracle stress test still detects overlap through the counter in RunCtx.

Removed members and comments: a search outside the kanban folder found no remaining use of MaxConcurrentStepCount, ElseName or IsRefuseOthers. The rewritten Design regions match the code, including exit bindings living in Transitions. The trace-coverage.explain.cs comment is left for task 085, as the card requires.

Record: Results and How to validate cover each changed area with named test filters.
