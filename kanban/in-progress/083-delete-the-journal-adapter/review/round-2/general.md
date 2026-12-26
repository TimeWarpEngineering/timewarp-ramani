# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28a068edda486a880e402120849098449f3fe26f..a98244b0b33dd3bdb454605575ff97ed979002cf
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani/machine-configuration.cs:23

Opportunity (documentation drift caused by this change). Core Design comments still described the deleted adapter, and the reworded JSON shape line contradicted the sentence after it. Trigger (produced): reading those regions at 28a068e. Fixed in 8e0abe8, comments only: (a) machine-configuration.cs now says the original JSON held only activeStates, that 060-006 added history, and that submachines is null unless one is active; (b) i-machine-step-observer.cs says a host can buffer steps for asynchronous storage; (c) machine-definition-changed-exception.cs says a storing host can supply StepNumber and Ramani leaves it null; (d) i-restorable-machine.cs no longer names a journal adapter; (e) machine-step-outcome.cs and machine-submachine-slot.cs justify the JSON names by existing stored data. Each statement was checked against the code. Recurrence: none proposed; this is a one-time deletion.

### M2 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-ramani/machine-definition-changed-exception.cs:39

Opportunity (deletion). Core API that only the adapter used is left behind. Trigger (produced): only MachineJournal.RestoreAsync passed stepNumber, so MachineDefinitionChangedException.StepNumber, its constructor parameter and the ' at step N' message branch have no user in this repo. JsonStringEnumMemberName("Discarded") in machine-step-outcome.cs and JsonPropertyName("configuration") in machine-submachine-slot.cs exist only so previously stored data reads back, and the tests that pinned that JSON went with the adapter. Impact: unused public surface and an untested compatibility layer; no behavior breaks. Fix: delete the parameter, property, message branch and both attributes, with the matching sentence in documentation/refusals-and-exhaustiveness.md. Recurrence: none proposed. Wontfix rationale: the card says 'Change only what this card names', and it names the project, its tests and its package entry, not the core API. Recommended as a follow-up task; none was found in this repo's to-do column.

## Reviewer notes

Reviewed the delta since round 1 (28a068e to a98244b): one product commit, 8e0abe8, that changes only Purpose and Design comments in six files under source/timewarp-ramani, plus kitchen files. Checked every place M1 listed against the code. The JSON shape text agrees with the MachineConfiguration constructor, where history and submachines are optional, and with the deleted JSON context, which omitted nulls. The observer text agrees with the emitted NotifyStep call. StepNumber is an optional constructor argument that defaults to null. Searched the rest of the tree for journal and Taratibu mentions: what remains uses 'journal' as a general word for stored step history, or names Taratibu as a separate product, and none describes the deleted adapter. The recorded build, pack and audit predate this comment-only delta, which cannot change runtime behavior; CI covers the final commit. The goal restatement still matches the task. Conclusion: M1 is fixed, M2 stays wontfix as out of the card's scope, and there are no new findings.
