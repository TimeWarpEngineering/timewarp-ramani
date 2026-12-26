# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d613456f8231fce2f9109c2b003f581f32ff9951..28a068edda486a880e402120849098449f3fe26f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani/machine-configuration.cs:23

Opportunity (documentation drift caused by this change). The deletion updated some core comments and left others describing the deleted adapter, and one reworded line is now wrong. Trigger (produced): reading these Design regions at HEAD. (a) machine-configuration.cs:23 now says 'The original JSON shape was { activeStates, history }', but the next sentence says rows before 060-006 had no `history` member, so that was not the original shape. (b) i-machine-step-observer.cs:6-8 says 'A journal adapter buffers steps here and appends them after Send returns', which describes the deleted MachineJournal in the present tense. (c) machine-definition-changed-exception.cs:7-8 and :17 say StepNumber is set when a journal adapter finds the mismatch; nothing in this repo sets it now. (d) i-restorable-machine.cs:2 and :24 still say 'or a journal adapter' and 'A journal calls this', while the matching sentence in documentation/refusals-and-exhaustiveness.md was changed to hosts and observers. (e) machine-step-outcome.cs:16-17, machine-submachine-slot.cs:20-21 and machine-configuration.cs:35-36 still justify the JSON names and shape by journal rows, while the matching sentence in the documentation was changed to 'existing data'. Impact: Design regions are intent evidence, and these point at a component that no longer exists; the Results claim that the comments describe the remaining APIs is only partly true. Fix: comments only. State the JSON shape correctly (activeStates, plus history since 060-006, plus submachines when one is active), and reword the listed places to a host that observes or stores steps. For StepNumber, say it is for a host that stores numbered steps and that Ramani itself leaves it null. Recurrence: none proposed; this is a one-time deletion.

### M2 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-ramani/machine-definition-changed-exception.cs:39

Opportunity (deletion). Core API that only the adapter used is left behind. Trigger (produced): only MachineJournal.RestoreAsync passed `stepNumber`, so MachineDefinitionChangedException.StepNumber, its constructor parameter and the ' at step N' message branch are now always null or unused; a search of the org master checkouts found no other user. Likewise JsonStringEnumMemberName("Discarded") at machine-step-outcome.cs:49 and JsonPropertyName("configuration") at machine-submachine-slot.cs:39 exist only so old journal rows read back, and the tests that pinned that JSON were deleted with the adapter. Impact: unused public surface and an untested compatibility layer; no behavior breaks. Fix: delete the parameter, the property, the message branch and both attributes, with the matching sentence in documentation/refusals-and-exhaustiveness.md. Recurrence: none proposed. Wontfix here: the card says 'Change only what this card names', and it names the project, its tests and its package entry, not the core API. Recommended as a follow-up task.

## Reviewer notes

Reviewed the full diff from d613456f to 28a068e against the task card, the implementer's goal restatement, and the task 057 repository-review text for RR-hosts-05, -06 and -11. The deletion is complete: no code, project, solution, package or release-set reference to the adapter remains, and the release list, the releasing guide and the 14 packable projects agree on count. RR-hosts-05 and the three adapter rows of RR-hosts-11 go away with the code. The implementer's record says the other RR-hosts-11 rows were already corrected, and the repository review assigned those to a separate task. The deleted tests covered adapter behavior; the core tests still cover restore for flat, history, orthogonal, submachine and deferred machines and definition-hash refusal. What was lost is the only test of the JSON shape of core types, which has no user in the org (M2). The remaining source changes are comments only, apart from the release-set lists in the dev CLI. The recorded build, pack and audit results cover the change; no local test run was recorded, and the record leaves the remaining suite to CI. Conclusion: no bugs, one open documentation finding (M1), and one deletion follow-up outside the card's scope (M2, wontfix).
