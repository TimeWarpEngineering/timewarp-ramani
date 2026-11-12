# Trace coverage report and given/when/expect helper

## Description

Add a trace coverage (conformance) report to Ramani, inspired by Specter's given/when/expect scenarios (https://github.com/devagrawal09/specter). Report declared transitions and refusals that no trace exercises, and trace steps that match no declared transition. Complements `.Exhaustive()`. Source: Akili eval evaluations/2026-11-12-specter.md, https://github.com/TimeWarpEngineering/timewarp-intel/pull/125; Busara verdict D GREEN with B (REWORK) and M (GREEN) folded in.

## Requirements

- Coverage report: unexercised declared transitions/refusals; trace steps matching no declaration.
- Run it over the existing example machines (TaskPhase, HumanMerge, ReviewLoop and the rest) and record findings.
- Failure assumption to test: example machines have transitions no trace exercises. If the report finds no gaps, keep only the helper decision and skip further work.
- Thin given/when/expect helper over existing trace files ONLY where it measurably shortens them.
- Add one sentence to test docs: checks cover declared traces, not every possible history.

## Checklist

- [ ] Coverage report implemented
- [ ] Run over example machines, findings noted
- [ ] Helper added only where it removes boilerplate (or noted as not needed)
- [ ] Verification-limits sentence in test docs

## Session

- Created: 3731983 (2026-11-12)

## Notes

- Do not adopt Specter itself (runtime, editor, JSON export, persistence all KILLed).
