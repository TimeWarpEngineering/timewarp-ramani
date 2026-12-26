# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 96d12a3c5c90ea48750e2d4f7eac74cb56a28773..c311bc1094f86e785760073b005946754031909c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/reader-diagnostics.cs:49

Violation. The static Roslyn reader was not updated for multi-line Build() messages. FromBuilder matches one rule id at the start of exception.Message and puts the rest into a single RamaniReadDiagnostic. Trigger (produced): any use case, interaction or package chain with two validation errors, read by RamaniModelReader through ChainReplayer.Invoke (chain-replayer.cs:187), for example .Associate("ghost", "a") plus a self-include. Impact: the reader returns one diagnostic with the first rule's id, and its Message contains a newline followed by the next 'XX000: ...' line. Later rules have no diagnostic of their own, so filtering or counting by Id is wrong, and DevTools (ramani-diagram-model-reader.cs ToDiagramDiagnostic) shows the merged text. This breaks the contract in ramani-read-diagnostic.cs ('One diagnostic about a read model', whose id is the rule's own) and makes the FromBuilder Design note ('The validators throw "XX000: text"') false. Fix: return one RamaniReadDiagnostic per error from a builder exception, starting a new one at each line that begins with a rule id and keeping a message with no rule id whole as RMR009. Carry the list through ReplayAbortException and add all of them in ChainReplayer.ReadModel and the other catch sites (object-model-chain-reader.cs:88, class-model-chain-reader.cs:80 and 84). Update the Design notes in reader-diagnostics.cs and chain-replayer.cs. Recurrence: add a test in tests/timewarp-ramani-roslyn-tests/reader/replayed-models.cs that reads a chain with two errors under different rules and expects two diagnostics, each with its own id and a single-line message. Found by reading the code; no command was run.

## Reviewer notes

Reviewed the full diff against the task and the implementer's restatement, the five builders, their validators and diagnostic records, the linked-file project changes, the new tests, the recorded Results, and the code that consumes Build() exceptions.

The builders are correct. All four ConformanceDiagnostic records return Message from ToString(), so joining the records gives the messages unchanged, and a single error keeps its original text. BuildErrors filters on error severity and leaves out OM009 for object models, as before. The use case builder still ignores warnings, and the interaction and package records have no severity, so treating every diagnostic as blocking is right. Interaction validation now covers the root and every collaborator against the same catalog.

AsciiIdentifier behaves the same as the three removed copies: callers reject null or empty first, and C# keywords stay valid. The four public diagnostic records stayed where they were, as the card requires. Each new test checks that there are exactly two lines and that they are in order, and no existing assertion was weakened.

The gap is downstream. TimeWarp.Ramani.Roslyn replays use case, interaction and package chains into these builders and parses the exception message for one rule id, so several errors now collapse into one wrongly labelled diagnostic (M1). The recorded test runs do not include that project's reader tests, and those tests have no two-error case.
