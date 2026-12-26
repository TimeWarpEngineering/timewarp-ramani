# RR-hosts-11 by gpt-6.3-astra (reviewer-codex)

RR-hosts-11 Revise

The documentation drift is real. `documentation/refusals-and-exhaustiveness.md:51` uses `Outcome`, but `source/timewarp-ramani/machine-step.cs:33` declares `MachineStepOutcome`. Copying the example causes a compile error.

**Corrected claim.** The notices omit two direct Pele references, `TimeWarp.Ramani.Packages.Pele` and `TimeWarp.Ramani.Roslyn` (`*.csproj:20,27` respectively). Blazor references Pele transitively through its adapters (`timewarp-ramani-blazor.csproj:31–35`).

The journal comments overstate rename safety. Restore reconstructs deferred signals through the host’s `SignalReader` (`machine-journal.cs:169,235–263`). The test reader matches the stored type name and deserializes the payload (`gate-journal.traces.cs:38–40`). Renames can therefore break restoration when the reader lacks a mapping for the old name. Ordinary historical signals remain unreplayed. Taratibu has `FileJournal`, and ganda master contains no `TaskWorkFileJournal` declaration.

The demo’s class generator runs, but `task-phase-model.cs:7–8` describes whether drawing requires it. Clarify that distinction. `DiagramStage.razor:6` omits the ObjectModels and Packages callers.

Correct the example and prose, and compile the documentation example in a regression test. Keep journal replacement contingent on verifying serialization compatibility. The evidence supports an Opportunity.

ORACLE_RESULT: Done

Status: complete
