# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0182a857a61162be7bcfd1670090756b45cda286..0cda5720d7d0f06df9783f65c1767a2b3be5285b
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/state-builder.submachine.cs:75

Opportunity (documentation drift). The Scope (SM025) paragraph did not say that history of either kind inside a machine used as a submachine is SM025. Fixed: it now says so, gives the reason (an inactive submachine has no snapshot slot, so a restore would lose the history), and limits the allowed shallow history to the containing machine's history over a submachine state. This agrees with the SM025 entry in ramani-diagnostics.cs.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/models/machine-extraction.cs:7

Opportunity (documentation drift). The Design region said the model is null after an SM012 or SM023 read failure. Fixed: it now says MachineModel is null for a placement failure (SM022) or when TState is not a concrete enum (SM012), and that a stopped read still returns a model with empty lists and error diagnostics, so callers must check the diagnostics. The TState case was missing from the round 1 finding, and the implementer was right to add it. MachineChainLocator has exactly these two paths that return an extraction with a null model.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/diagnostics/ramani-diagnostics.cs:122

Opportunity. SM032 had no entry in the Design catalogue. Fixed: an SM032 Warning entry follows SM024. It covers both spellings, the source state and the states inside it, and why it is a warning. It matches ReportUnraisedViolations.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/generator/ramani-generator.phase4-diagnostics.cs:395

Opportunity. The nested invariant case could pass without generating anything. Fixed: it now asserts nestedRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem(), so a generator error that stops emission fails the test. The recorded run of this class passed 19 of 19.

## Reviewer summary

Round 2 reviewed the fix pass for task 074 (0182a857 to 0cda5720). All four round 1 findings are fixed, I found nothing new, and the review is clean.

The fix pass changes three Design comments and adds one test assertion. No product behaviour changed. I checked each comment against the code it describes, and they agree.

I ran no build, tests or audit, and no targeted command. The implementer's record for the fix pass shows the build passing with 0 errors, the edited test class passing 19 of 19, and the audit passing with 0 failures. One comment was reworded after that build. The full test suite has no recorded local run and is left to CI. The branch was 7 commits behind master when I checked.

The implementer's restated goal still matches the card, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged for the host.
