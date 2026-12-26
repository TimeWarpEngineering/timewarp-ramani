# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d8d3b8470a488d0d07cc5f2eab80260598aaae79..c288fbff149430c61249cbb0c697b64ea0b0f3bd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix


Opportunity. On the /classes page (evidence/diagram-stage.png), the "Checkout 0..1" and "Claim 1" end labels of the Claim to Worktree composition print over each other, so neither reads cleanly. Trigger (produced): open /classes with TaskPhaseModel selected. Impact: the role names and one multiplicity on that line are hard to read. Fix: give the two end labels separate positions, or widen the gap between the classes, in the diagram layout code. Recurrence: a layout test that checks the end labels of a short association do not intersect. Wontfix here: this change edits only comments in the demo, so it did not cause the overlap, and the card says to change only what it names.

## Reviewer notes

I compared the diff with the task, the implementer restatement and the RR-hosts-11 table in task 057. The restatement matches the task, so there is no misread.

- Guide: `MachineStep` declares `MachineStepOutcome`, so the corrected pattern is right. No other `Outcome:` pattern is left in the documentation, samples or readme.
- Test: it extracts the first csharp block under "The caller reads the step", checks that the block is the CloseDoor example, and compiles it with the real `door-machine.cs` through the generator driver. It asserts no generator exception and no compile errors. Reverting the property name would fail it.
- Notices: the six packages listed as direct references match the six projects with a `TimeWarp.Pele` package reference. The Blazor project has only project references to the adapters, as the text now says.
- Demo comments: the class-model generator is wired into the demo as an analyzer, and the `program.cs` Design region confirms the emitted `Task` record. All six pages use `DiagramStage`, so describing it as shared by each demo page is correct and will not go stale as the old list did.
- Record: `## Results` and `### How to validate` cover the change. The recorded 14 tests match the 14 test methods in the class.
- Screenshot: the page heading, selected list item, story text and drawing all agree on TaskPhaseModel, and the placement is sound. The only defect is the label overlap in M1.
