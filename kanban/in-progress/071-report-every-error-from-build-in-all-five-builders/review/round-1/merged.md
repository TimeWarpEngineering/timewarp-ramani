# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 96d12a3c5c90ea48750e2d4f7eac74cb56a28773..c311bc1094f86e785760073b005946754031909c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/reader-diagnostics.cs:49

Violation. The static Roslyn reader was not updated for multi-line Build() messages. FromBuilder matches one rule id at the start of exception.Message and puts the rest into a single RamaniReadDiagnostic. Trigger (produced): any use case, interaction or package chain with two validation errors, read by RamaniModelReader through ChainReplayer.Invoke (chain-replayer.cs:187), for example .Associate("ghost", "a") plus a self-include. Impact: the reader returns one diagnostic with the first rule's id, and its Message contains a newline followed by the next 'XX000: ...' line. Later rules have no diagnostic of their own, so filtering or counting by Id is wrong, and DevTools (ramani-diagram-model-reader.cs ToDiagramDiagnostic) shows the merged text. This breaks the contract in ramani-read-diagnostic.cs ('One diagnostic about a read model', whose id is the rule's own) and makes the FromBuilder Design note ('The validators throw "XX000: text"') false. Fix: return one RamaniReadDiagnostic per error from a builder exception, starting a new one at each line that begins with a rule id and keeping a message with no rule id whole as RMR009. Carry the list through ReplayAbortException and add all of them in ChainReplayer.ReadModel and the other catch sites (object-model-chain-reader.cs:88, class-model-chain-reader.cs:80 and 84). Update the Design notes in reader-diagnostics.cs and chain-replayer.cs. Recurrence: add a test in tests/timewarp-ramani-roslyn-tests/reader/replayed-models.cs that reads a chain with two errors under different rules and expects two diagnostics, each with its own id and a single-line message. Found by reading the code; no command was run.

## Reviewer summary

Round 1 review of task 071 at c311bc1. The five builders do what the card asks: each Build() now throws one InvalidOperationException with every blocking message on its own line, in validator order. Warnings and OM009 still do not throw. The interaction builder now also validates every referred interaction. The ASCII identifier check is one internal file linked into the interaction, use case and package projects, and the private copies are gone. The implementer's restatement matches the task, so there is no misread.

One bug is open (M1). TimeWarp.Ramani.Roslyn parses the builder's exception message to get a rule id, and it was not updated for multi-line messages. A use case, interaction or package chain with two errors is now reported as a single diagnostic under the first rule's id, with the second rule's line buried in its text. DevTools shows that text.

I ran no build, test or audit, and no targeted command. M1 comes from reading the code. The recorded Results cover the build, the audit and the five edited test classes run individually. They do not cover a full suite run or the Roslyn reader tests; the existing reader tests use only single-error chains, so they would not catch M1.

One point I did not raise as a finding: some interaction messages (for example a bad receiver) do not name the interaction. That wording predates this change, but errors from the root and from a referred interaction now appear together. I added the review status to work.md. There is no disposition yet.

## Reviewer detail

fix pass needed for open findings M1
