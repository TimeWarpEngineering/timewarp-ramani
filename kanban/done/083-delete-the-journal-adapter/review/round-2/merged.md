# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28a068edda486a880e402120849098449f3fe26f..a98244b0b33dd3bdb454605575ff97ed979002cf
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-configuration.cs:23

Opportunity (documentation drift caused by this change). Core Design comments still described the deleted adapter, and the reworded JSON shape line contradicted the sentence after it. Trigger (produced): reading those regions at 28a068e. Fixed in 8e0abe8, comments only: (a) machine-configuration.cs now says the original JSON held only activeStates, that 060-006 added history, and that submachines is null unless one is active; (b) i-machine-step-observer.cs says a host can buffer steps for asynchronous storage; (c) machine-definition-changed-exception.cs says a storing host can supply StepNumber and Ramani leaves it null; (d) i-restorable-machine.cs no longer names a journal adapter; (e) machine-step-outcome.cs and machine-submachine-slot.cs justify the JSON names by existing stored data. Each statement was checked against the code. Recurrence: none proposed; this is a one-time deletion.

### M2 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani/machine-definition-changed-exception.cs:39

Opportunity (deletion). Core API that only the adapter used is left behind. Trigger (produced): only MachineJournal.RestoreAsync passed stepNumber, so MachineDefinitionChangedException.StepNumber, its constructor parameter and the ' at step N' message branch have no user in this repo. JsonStringEnumMemberName("Discarded") in machine-step-outcome.cs and JsonPropertyName("configuration") in machine-submachine-slot.cs exist only so previously stored data reads back, and the tests that pinned that JSON went with the adapter. Impact: unused public surface and an untested compatibility layer; no behavior breaks. Fix: delete the parameter, property, message branch and both attributes, with the matching sentence in documentation/refusals-and-exhaustiveness.md. Recurrence: none proposed. Wontfix rationale: the card says 'Change only what this card names', and it names the project, its tests and its package entry, not the core API. Recommended as a follow-up task; none was found in this repo's to-do column.

## Reviewer summary

Round 2 found no new problems, and M1 is fixed. No finding is open, so the review ends as accepted-exceptions because M2 stays wontfix.

I reviewed the changes from 28a068e to a98244b. The only product change is comment text in six files under `source/timewarp-ramani/`.

- **M1 (fixed):** the JSON shape text now says the first form held only `activeStates` and that history came later, which agrees with the sentence after it. The other listed comments now describe a host that observes or stores steps, and `StepNumber` is described as null unless the host supplies it. I checked the comments against the code they describe, including how the generated machine calls the observer.
- **M2 (wontfix):** `MachineDefinitionChangedException.StepNumber` and two JSON name attributes have no user left in this repo. The card limits the change to what it names, so this needs a follow-up task. I found none in this repo's to-do column.

Some core comments still use the word "journal" for any stored step history. They do not describe the deleted adapter, so I raised nothing on them.

I ran no build, tests or audit. The implementer's recorded build, pack and audit results date from before the comment-only fix pass, and no local test run is recorded. CI still has to run the remaining test suite.

The implementer's goal restatement matches the task, so there is no misread to record. In `work.md` I repaired a garbled heading that had split the review notes out of `## Results`, and added the round 2 disposition. That file is unstaged for the host.
