# Round 1 — general
**Date:** 2026-11-23
**Scope reviewed:** branch `task/034-ancestor-aware-signal-introspection-and-dynamic` vs `master` (1329 lines). Goal restatement and original task in `task.md`. Recorded `## Results` and `### How to validate`.

## Summary

The branch adds `SignalsEffectiveIn` on every generated machine and a context-factory overload of `.Refuse<TSignal>` beside the constant one. Flat machines delegate the query to `SignalsHandledIn` and emit no extra arrays. Hierarchical and orthogonal machines precompute one array per state that has any effective signal, innermost first, declaration order within each level, duplicates dropped by signal type. The factory row is an explicit refusal in the builder, the interpreter (SM023, SM030, exhaustiveness, no SM029), dispatch (including orthogonal `Plan` and submachine propagation), `SignalsRefusedIn`, Mermaid, Pele (the existing refusal line reads the trigger, not the reason text), and the definition hash (`reasonFactory` only on a dynamic row). Snapshot `DefinitionHash` constants are unchanged. The recorded build, the named test classes, and `ganda repo audit` cover the change. The optional `Func<TContext, TSignal, string>` overload is absent because the task allows it only when it shares the same emitter path; the restatement records that it does not. No misread. No defects.

## Issues

<!-- none -->
