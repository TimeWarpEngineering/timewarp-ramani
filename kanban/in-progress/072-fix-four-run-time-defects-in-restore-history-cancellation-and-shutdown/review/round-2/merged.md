# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5b2a6e15cfcb3c885bf53ab11028357cebdb8524..33e9dfb03e71ee8ceac99f26b76831159945d81a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-mailbox.cs:235

Opportunity. The host-token release (RR-machine-emit-06) had no regression check, so the leak could return unnoticed if either Dispose call were removed. Fixed in c5503a9: tests/timewarp-ramani-tests/uml-conformance/machine-mailbox.cs has one test for Complete and one for a failed pump. Each captures the original registration while the host token stays alive, and asserts that Unregister returns false after shutdown, which holds only if the mailbox already removed it. The registration is exposed as an internal property with a private setter. work.md records the run as 2/2 passed.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-mailbox.cs:50

Opportunity, documentation drift. The idle and failure text did not say that a failed pump cancels its running activities and that WhenIdleAsync waits for them. Fixed in c5503a9: the mailbox Design region, the emitted WhenIdleAsync summary in machine-emitter.activity.cs, and documentation/refusals-and-exhaustiveness.md now state it, and the oracle-run snapshot matches the emitted summary.

## Reviewer summary

Round 2 review of task 072 at 33e9dfb, covering the changes since round 1 (5b2a6e1). M1 and M2 are both fixed, I found nothing new, and no finding is open. The disposition is clean.

M1 (host-token release had no test): a new test file, tests/timewarp-ramani-tests/uml-conformance/machine-mailbox.cs, covers both Complete and a failed pump. Each test keeps the host token alive, captures the original registration, and checks that it is already gone after shutdown. Removing either Dispose call would make the matching test fail.

M2 (outdated text): the mailbox Design text, the generated WhenIdleAsync summary and the host guide now say that a failed pump cancels the running activities and that WhenIdleAsync waits for them. The oracle-run snapshot matches the new summary.

The only product code change is that the mailbox's registration field became an internal property with a private setter, so the tests can read it. Behavior is unchanged.

I ran no build, tests or audit, as instructed. The recorded results show the build passing with 0 errors, the mailbox tests 2/2, the do-activity tests 29/29, the generator emit tests 23/23 and the audit with 0 failures. The history tests (14/14) were run on the first implementation only; the fix pass did not touch history code. The branch is 4 commits behind master, but those commits only change kanban files and merge without conflict.

The goal restatement matches the task, so there is no misread to record. I added the round 2 result and the disposition to work.md and left it unstaged.
