# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 859fa96494abbb9ccc685927737b8c3666e99496..6fda848d8602a457321e3a3a0171a35d0d8eeeb1
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.cs:312

Violation, constructed. In the nested form, a behavior that reads a generated member still stops the read when another State call follows. Trigger (constructed; the review in task 057 found no org product that uses the refusal factory overload, and I found no machine in this repo with this shape): `.State(S.Idle, i => i.On<Go>().GoTo(S.Busy).Done().Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")).State(S.Busy, ...)`. Impact: SM012 says 'State' is not a Ramani builder call, and nothing is generated. The implementer recorded that Roslyn returns no symbol and no candidates for the second State call, so ResolveCall has nothing to choose from. Targeted command: `dotnet run --project /tmp/r073-NMuW/probe.csproj` (scratch project, since deleted) against the built generator, run to learn whether the new Refuse path is worse than the other behaviors. It is not: `.Entry` with a generated member fails the same way, and both work in the flat form and in the last nested state. The limit is older than this change. Fix: in a separate task, resolve a call that has no candidates from the known builder type and the method name. Recurrence: a generator test with a nested state that reads a generated member, followed by another state. Wontfix here: constructed trigger, recorded once, and the card says to change only what it names.

## Reviewer summary

The fix is correct and does what the card asks. When both one-argument Refuse overloads fit, a lambda argument now selects the overload that takes a delegate. The Design comment is corrected, and a regression test uses the exact factory named on the card. The implementer's restatement matches the task, so there is no misread to record.

I reviewed the diff and the recorded results, and did not run the build, the test suite or the audit. The record shows a passing build, seven passing tests in the affected class, and an audit with zero failures. The implementer also recorded that the original generator rejected the chain with SM012.

I ran one targeted probe, `dotnet run --project /tmp/r073-NMuW/probe.csproj`, against the already built generator, to see whether the fix also holds inside `.State(id, configure)`. I deleted the probe afterwards.
- The refusal factory generates and compiles in the flat form, and in the nested form when it is in the last state.
- In the nested form with another `.State(...)` after it, the generator still stops with SM012 on that second State call.
- `.Entry` fails the same way there, so this is an older generator limit and not a defect in this change.

I recorded that limit as M1, wontfix. No org product uses the refusal factory overload, and the card limits the change to what it names.

Follow-up: I found no open card for the nested limit. Task 074 (wrong and missing errors from the machine generator) looks like a natural home for it. The version bump to beta.37 is right because beta.36 is already tagged, and the BannedSymbols text change is a skill-name correction.

I added the review disposition to Results in work.md and left it unstaged for the host.
