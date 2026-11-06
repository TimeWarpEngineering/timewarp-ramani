# Split Ramani runtime and Ramani.Pele files of 500+ lines

Re-homed from timewarp-taratibu task 066-002 (2026-11-06): these files moved here with
timewarp-ramani task 002; taratibu archived its copy.

## Description

Split every file below (500+ lines; counts as recorded in `.timewarp/line-cap-baseline.json`) into cohesive
files under 500 lines, with no behaviour change. Area: Ramani runtime and Ramani.Pele.

| Lines | File |
|------:|------|
| 886 | `source/timewarp-ramani/state-machine-builder.cs` |
| 801 | `source/timewarp-ramani/state-builder.cs` |
| 669 | `source/timewarp-ramani-pele/statement-writer.cs` |

See **Split rules** below.

## Goal (implementer restatement)

Break the three oversized runtime files (`state-machine-builder.cs`, `state-builder.cs`,
`statement-writer.cs`) into `partial` class files grouped by concern, each under 500 lines,
without changing any behaviour, public API, or generated output.

Acceptance criteria:

- Each of the three files and every new part is under 500 lines.
- Members move verbatim; the only edits are partial modifiers, file headers, and comment
  cross-references that point at the part now holding the text.
- Every new file has `#region Purpose`; Design text moves with the members it describes.
- The three entries are removed from `.timewarp/line-cap-baseline.json`.
- `./bin/dev build` passes; `./bin/dev test` passes with the same count as before (660) and 0 failed;
  `ganda repo audit` is clean.

## Checklist

- [x] Record the test count before (`./bin/dev test`)
- [x] Split `source/timewarp-ramani/state-machine-builder.cs`
- [x] Split `source/timewarp-ramani/state-builder.cs`
- [x] Split `source/timewarp-ramani-pele/statement-writer.cs`
- [x] Every resulting file under 500 lines (exceptions recorded with reason)
- [x] `./bin/dev build`, `./bin/dev test` (same count, 0 failed), `ganda repo audit`

## Split rules (from taratibu 066)

- **No behaviour change.** Pure moves and partial-class splits; no public API rename, no
  logic edits. Generated source text from the Ramani generator stays byte-identical (the
  generator snapshot tests prove it).
- **Split by responsibility**, not by line count. C# `partial` types with dot-suffixed
  kebab-case file names that name the concern (`machine-emitter.orthogonal.cs`).
- Every resulting file under 500 lines (aim 150–400); a single member over 500 lines is
  extracted only as a pure move, otherwise recorded under Results as an exception.
- `#region Purpose` on every new file; move the matching `Design` content with it.
- Tests keep their names; equal test count before and after, both recorded under Results.
- **Line-cap baseline:** delete each file's entry from `.timewarp/line-cap-baseline.json`
  in the same PR once it is at or under 500 lines (a stale entry fails
  `source-file-line-cap`).
- Gates: build, full test suite (same count, 0 failed), `ganda repo audit`.
- Agents decide open questions themselves and record them under Results; no human wait.

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 066-002
- Implement (2026-11-06): split the three files into partial classes; baseline 660 tests, after 660, 0 failed.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8ca339f9-a27b-4d33-b6c9-cbcb136acbcc, max-turns 500, Done — 2026-11-06T15:29:01Z
- Review oracle: round 1, effort 3, roster general. Grok session 01a1b17a-efd9-79c3-8b6c-aff97d017a58, turn cap 200. Disposition clean (0 findings). Build, 660 tests, and ganda repo audit re-run green — 2026-11-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a1b17a-efd9-79c3-8b6c-aff97d017a58, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b17a-efd9-79c3-8b6c-aff97d017a58, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-06T15:40:34Z

## Results

Test count: **660 before, 660 after**, 0 failed (classes 123, taratibu 30, ramani 481, pele 26).

| File | Lines | Concern |
|------|------:|---------|
| `source/timewarp-ramani/state-machine-builder.cs` | 310 | Declaration surface (Initial, State, Submachine, EntryPoint, ExitPoint, Final, Choice, Junction), duplicate checks, Phase 2 decisions |
| `source/timewarp-ramani/state-machine-builder.build.cs` | 376 | `Build()` lowering plus Flatten, triggers, invariants, guards, submachine context check; UML rules Design |
| `source/timewarp-ramani/state-machine-builder.resolve.cs` | 225 | Region checks, cross-region refusal (SM011), target resolution |
| `source/timewarp-ramani/state-builder.cs` | 324 | Entry and exit, implicit region (Initial, State, Final, History), named regions, On, Done, Complete |
| `source/timewarp-ramani/state-builder.deferral-invariants-completion.cs` | 164 | 060-007: Defer, Invariant, OnViolation, OnCompletion, with their Design |
| `source/timewarp-ramani/state-builder.do-activity.cs` | 131 | 060-008: Do, OnFault, SetDoActivity, with their Design |
| `source/timewarp-ramani/state-builder.submachine.cs` | 220 | 060-009: Submachine, ViaEntry, ViaExit, submachine guards, with their Design |
| `source/timewarp-ramani-pele/statement-writer.cs` | 394 | Collection, id assignment, `Write()`, state statements, edge order |
| `source/timewarp-ramani-pele/statement-writer.ids.cs` | 106 | Ids (IdentifierOf, Fresh, IsSafe, IdOf) and statement shapes, classes |
| `source/timewarp-ramani-pele/statement-writer.text.cs` | 196 | Label text: Text escaping, compartment, transition labels, type names |

Decisions (agent-made):

- Members moved verbatim, done by line-range slicing plus a sorted-line diff that confirms no code line was
  lost or changed. The only non-move edits: the `partial` modifiers, a new header on each file, one
  pointer line per main Design, and "060-008, below" changed to name the file that now holds that text.
  One misindented `GuardOf` line (4 spaces) was re-indented to 2 spaces.
- All fields stay in the main file of each type, so static initializer order across partial files is
  not a concern (`Keywords` stays beside the other fields).
- The secondary partial declarations repeat `where TState : struct, Enum` and leave out the base
  interface. XML docs stay on the main declaration only.
- No exceptions: every file is under 500 lines. The three baseline entries are removed from
  `.timewarp/line-cap-baseline.json`.
- Gates: `./bin/dev build` (0 warnings), `./bin/dev test` (660 passed), `ganda repo audit` (all pass,
  `source-file-line-cap` included). The audit needed no fixes.

### How to validate

Smoke:

```bash
./bin/dev build && ./bin/dev test && ganda repo audit
wc -l source/timewarp-ramani/state-machine-builder*.cs source/timewarp-ramani/state-builder*.cs source/timewarp-ramani-pele/statement-writer*.cs
```

Expect: build succeeds with 0 warnings; tests report `total: 660`, `failed: 0`; the audit prints
"Repository passes all audit checks." with `source-file-line-cap` PASS; every listed file is under 500 lines.

### Review

Round 1, effort 3, roster general (Grok session 01a1b17a-efd9-79c3-8b6c-aff97d017a58, 2026-11-06). Disposition: **clean**. Final counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. No findings were raised. The goal restatement matches the original task; no misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

The review compared class-level member fragments of `StateMachineBuilder`, `StateBuilder`, and `StatementWriter` with the parent of 8a6c165. The whitespace-collapsed multiset matches. The only text differences are the comment edits and the `GuardOf` indent already recorded above. It re-ran `./bin/dev build` (succeeded, 0 errors; the one warning is the pre-existing CM004 on the untouched `abstract-leaf.cs` fixture), `./bin/dev test` (total 660, failed 0, skipped 0), and `ganda repo audit` (38 passed, 0 failed, including `source-file-line-cap` and `kebab-path`).

## Review

- Round 1: Done
