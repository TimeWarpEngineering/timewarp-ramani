# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 859fa96494abbb9ccc685927737b8c3666e99496..6fda848d8602a457321e3a3a0171a35d0d8eeeb1
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-generators/interpreter/machine-interpreter.cs:312

Violation, constructed. In the nested form, a behavior that reads a generated member still stops the read when another State call follows. Trigger (constructed; the review in task 057 found no org product that uses the refusal factory overload, and I found no machine in this repo with this shape): `.State(S.Idle, i => i.On<Go>().GoTo(S.Busy).Done().Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")).State(S.Busy, ...)`. Impact: SM012 says 'State' is not a Ramani builder call, and nothing is generated. The implementer recorded that Roslyn returns no symbol and no candidates for the second State call, so ResolveCall has nothing to choose from. Targeted command: `dotnet run --project /tmp/r073-NMuW/probe.csproj` (scratch project, since deleted) against the built generator, run to learn whether the new Refuse path is worse than the other behaviors. It is not: `.Entry` with a generated member fails the same way, and both work in the flat form and in the last nested state. The limit is older than this change. Fix: in a separate task, resolve a call that has no candidates from the known builder type and the method name. Recurrence: a generator test with a nested state that reads a generated member, followed by another state. Wontfix here: constructed trigger, recorded once, and the card says to change only what it names.

## Reviewer notes

Reviewed the full branch diff (859fa96..6fda848), ResolveCall and its caller Dispatch, both Refuse overloads, the other public builder overloads, the test driver, the original finding in task 057, and the recorded results.

Correctness: the new filter runs only when a call has one argument, that argument is a lambda, and more than one candidate fits. Refuse is the only builder method in the public surface with two one-argument overloads, so no other call changes. If the filter leaves anything other than one candidate, the method still returns null and the generator still reports SM012. The corrected Design comment is accurate.

Test: the regression uses the factory from the card. It asserts no exception, no generator diagnostics, no compile errors, and that the emitted source contains the member access. No existing assertion was loosened. The one fixture change adds a Machine property to the context class.

Scope: the version bump follows the released beta.36 tag, and the BannedSymbols edit only corrects a skill name. The restatement matches the task. The recorded validation covers the change.

Conclusion: no open findings. One older limit in the nested form is recorded as wontfix.
