# Ramani: per-state explicit refuse without one source line per pair, plus a pair-exhaustiveness diagnostic

Re-homed from timewarp-taratibu task 068 (2026-11-06): these files moved here with
timewarp-ramani task 002; taratibu archived its copy.

## Description

Filed from timewarp-ganda 551-003 (review finding M12, 2026-11-04). Ganda's
`task` machine wants every (state, signal) pair to resolve to a GoTo, Internal,
Defer, or a named refusal. Today the only way to name a refusal per pair is one
`.On<TSignal>()` line per pair, which does not fit under ganda's 500-line file
cap for a machine with many states and signals. The alternative, `OnUnhandled`,
is one machine-wide partial hook that discards by default (UML 2.5.1
14.2.3.9.1), so a forgotten pair is silent unless the host remembers to throw.

## Requirements

- Builder surface: a per-state `.Refuse<TSignal>(reason)` and a per-state
  `.RefuseOthers(reasonFactory)` that the generator emits as explicit rows,
  so `SignalsHandledIn(s)` and the Mermaid output show them as refusals, not
  as absent.
- Generator diagnostic (warning by default, error when the machine opts in
  with `.Exhaustive()`): a state that handles no row, defer, or refuse for a
  signal type the machine lists.
- `OnUnhandled` stays for machines that want UML discard semantics. A machine
  that calls `.Exhaustive()` and still reaches `OnUnhandled` is a generator error.
- Tests named after the UML rule, citing the sub-clause, per the Ramani
  convention. Sample host (`samples/` here, or `timewarp-ramani-pele` when it carries one) updated.
- Ganda's interim is a reflection test over the built definition (551-003,
  decision on that task). When this ships, ganda switches to the diagnostic
  and keeps the test as the trace.

## Checklist

- [ ] `.Refuse<T>()` and `.RefuseOthers()` builder rows and emitted dispatch
- [ ] `.Exhaustive()` diagnostic
- [ ] Mermaid and `SignalsHandledIn` include refusals
- [ ] Tests and sample host
- [ ] Release on the TimeWarp feed; note the version on ganda 551-003

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 068
