# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d613456f8231fce2f9109c2b003f581f32ff9951..28a068edda486a880e402120849098449f3fe26f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani/machine-configuration.cs:23

Opportunity (documentation drift caused by this change). The deletion updated some core comments and left others describing the deleted adapter, and one reworded line is now wrong. Trigger (produced): reading these Design regions at HEAD. (a) machine-configuration.cs:23 now says 'The original JSON shape was { activeStates, history }', but the next sentence says rows before 060-006 had no `history` member, so that was not the original shape. (b) i-machine-step-observer.cs:6-8 says 'A journal adapter buffers steps here and appends them after Send returns', which describes the deleted MachineJournal in the present tense. (c) machine-definition-changed-exception.cs:7-8 and :17 say StepNumber is set when a journal adapter finds the mismatch; nothing in this repo sets it now. (d) i-restorable-machine.cs:2 and :24 still say 'or a journal adapter' and 'A journal calls this', while the matching sentence in documentation/refusals-and-exhaustiveness.md was changed to hosts and observers. (e) machine-step-outcome.cs:16-17, machine-submachine-slot.cs:20-21 and machine-configuration.cs:35-36 still justify the JSON names and shape by journal rows, while the matching sentence in the documentation was changed to 'existing data'. Impact: Design regions are intent evidence, and these point at a component that no longer exists; the Results claim that the comments describe the remaining APIs is only partly true. Fix: comments only. State the JSON shape correctly (activeStates, plus history since 060-006, plus submachines when one is active), and reword the listed places to a host that observes or stores steps. For StepNumber, say it is for a host that stores numbered steps and that Ramani itself leaves it null. Recurrence: none proposed; this is a one-time deletion.

### M2 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani/machine-definition-changed-exception.cs:39

Opportunity (deletion). Core API that only the adapter used is left behind. Trigger (produced): only MachineJournal.RestoreAsync passed `stepNumber`, so MachineDefinitionChangedException.StepNumber, its constructor parameter and the ' at step N' message branch are now always null or unused; a search of the org master checkouts found no other user. Likewise JsonStringEnumMemberName("Discarded") at machine-step-outcome.cs:49 and JsonPropertyName("configuration") at machine-submachine-slot.cs:39 exist only so old journal rows read back, and the tests that pinned that JSON were deleted with the adapter. Impact: unused public surface and an untested compatibility layer; no behavior breaks. Fix: delete the parameter, the property, the message branch and both attributes, with the matching sentence in documentation/refusals-and-exhaustiveness.md. Recurrence: none proposed. Wontfix here: the card says 'Change only what this card names', and it names the project, its tests and its package entry, not the core API. Recommended as a follow-up task.

## Reviewer summary

The journal adapter is deleted cleanly, and I found no bugs. One documentation finding (M1) is open and needs a small fix pass that touches comments only.

I checked these points by reading the diff and searching the repo:
- The project, its tests, both solution entries, the `TimeWarp.Taratibu` package version, the release-set entry and the readme and releasing-guide rows are gone.
- No code reference to the adapter remains in this repo.
- The release list, the releasing guide and the 14 projects marked packable agree on count.
- No org master checkout uses the adapter's types. timewarp-ganda still has the package references and global usings against a published version, and its to-do task 952 covers removing them. The card says this task does not wait for that.
- The core tests still cover restore for flat, history, orthogonal, submachine and deferred machines, plus definition-hash refusal.

M1: several core Design comments still describe the deleted adapter. One line this change reworded, in `machine-configuration.cs`, now contradicts the sentence after it.

M2 is recorded as wontfix. `MachineDefinitionChangedException.StepNumber` and two JSON name attributes have no user left in this repo, but the card limits the change to what it names. They suit a follow-up task.

I ran no build, tests or audit. The implementer recorded a passing build, pack and audit, and no local test run; CI runs the remaining suite. The implementer's goal restatement matches the task, so there is no misread to record. I added a review note to `## Results` in `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
