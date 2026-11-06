# Split Ramani generator files of 500+ lines

Re-homed from timewarp-taratibu task 066-001 (2026-11-06): these files moved here with
timewarp-ramani task 002; taratibu archived its copy.

## Description

Split every file below (500+ lines; counts as recorded in `.timewarp/line-cap-baseline.json`) into cohesive
files under 500 lines, with no behaviour change. Area: Ramani generators.

| Lines | File |
|------:|------|
| 3845 | `source/timewarp-ramani-generators/emitters/machine-emitter.cs` |
| 2706 | `source/timewarp-ramani-generators/interpreter/machine-interpreter.cs` |
| 1651 | `source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal.cs` |
| 559 | `source/timewarp-ramani-generators/emitters/mermaid-emitter.cs` |
| 538 | `source/timewarp-ramani-generators/ramani-generator.cs` |

See **Split rules** below.

## Goal (implementer restatement)

Break the five Ramani generator source files over the 500-line cap (machine-emitter.cs,
machine-interpreter.cs, machine-emitter.orthogonal.cs, mermaid-emitter.cs, ramani-generator.cs)
into partial-class files grouped by concern, each under 500 lines, without changing behaviour.

Acceptance criteria:
- Only moves: member bodies, signatures and names unchanged; `partial` is the only modifier added.
- Generated source from the Ramani generator is byte-identical before and after.
- Every new file has `#region Purpose`, and the Design text for its concern moves with it.
- Each split file's entry is removed from `.timewarp/line-cap-baseline.json`.
- `./bin/dev build` passes, `./bin/dev test` has the same count before and after with 0 failed, and
  `ganda repo audit` passes.

## Checklist

- [x] Record the test count before (`./bin/dev test`)
- [x] Split `source/timewarp-ramani-generators/emitters/machine-emitter.cs`
- [x] Split `source/timewarp-ramani-generators/interpreter/machine-interpreter.cs`
- [x] Split `source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal.cs`
- [x] Split `source/timewarp-ramani-generators/emitters/mermaid-emitter.cs`
- [x] Split `source/timewarp-ramani-generators/ramani-generator.cs`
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

## Results

Test count: **660 before, 660 after** (`./bin/dev test`: classes 123, pele 26, taratibu 30,
ramani 481), 0 failed, 0 skipped. `./bin/dev build` passes. `ganda repo audit` passes, including
`source-file-line-cap` ("No C# file exceeds the 500 line cap"). No audit fixes were needed.

The five baseline entries are gone from `.timewarp/line-cap-baseline.json`. Every split file now
has under 500 lines; the largest is `machine-emitter.activity.cs` at 450.

| Original (lines) | Now |
|---|---|
| `emitters/machine-emitter.cs` (3845) | `machine-emitter.cs` (336: Emit, EmitBody, constants, signal ids) plus `.lifecycle` 331, `.enter-exit` 159, `.behaviors` 106, `.dispatch` 200, `.fire` 353, `.pseudostates` 141, `.hierarchy` 332, `.pump` 322, `.settle` 167, `.deferral` 233, `.invariants` 221, `.activity` 450, `.submachine-protocol` 299, `.submachine-states` 277, `.writer` 78 |
| `emitters/machine-emitter.orthogonal.cs` (1651) | `machine-emitter.orthogonal.cs` 275 plus `.orthogonal-tables` 152, `.orthogonal-pump` 386, `.orthogonal-invariants` 167, `.orthogonal-dispatch` 284, `.orthogonal-fire` 242, `.orthogonal-enter-exit` 205 |
| `interpreter/machine-interpreter.cs` (2706) | `machine-interpreter.cs` 380 plus `.dispatch` 281, `.states` 361, `.regions` 200, `.pseudostates` 207, `.transitions` 283, `.triggers` 143, `.arguments` 302, `.deferral-invariants` 144, `.activities` 121, `.submachines` 217, `.pending` 176 |
| `emitters/mermaid-emitter.cs` (559) | `mermaid-emitter.cs` 162 plus `.diagram` 410 (the nested Diagram writer) |
| `ramani-generator.cs` (538) | `ramani-generator.cs` 137 plus `.submachines` 413 |

Decisions (made by the implementer, no human wait):
- **Moves only.** A script cut the files at member boundaries, with each member's leading comments
  moving with it. A check over the sorted multiset of code lines (Purpose and Design regions and
  blank lines excluded) shows only the expected changes: `namespace`, class declaration and brace
  lines for the new files, one `using Microsoft.CodeAnalysis.Text;` in
  `machine-interpreter.arguments.cs` (it uses TextSpan), and `partial` added to
  `MachineInterpreter`, `MermaidEmitter` and `RamaniGenerator`. `MachineEmitter` was already
  partial. No public API changed: `RamaniGenerator` keeps its name, `[Generator]` attribute and
  interface.
- **Byte-identical output, checked two ways.** The generator snapshot tests pass. Separately, the
  solution was built from `git archive HEAD` and from the branch with
  `EmitCompilerGeneratedFiles=true`. The 53 Ramani-generated files are the same set and
  byte-identical (`cmp`).
- **Design text moved verbatim.** Each concern's paragraph of the original Design region moved to
  its file; a design-line multiset check shows no original line lost. Lines added: a one-line
  "continued from ..." lead where a file holds bullets of a paragraph that starts elsewhere
  (settle, deferral, invariants, pseudostates, submachine-states), and a "Partial files (task 005)"
  pointer at the end of each original file's Design. Files with no matching Design (writer,
  behaviors, dispatch in the interpreter, pending, orthogonal-tables, orthogonal-fire,
  pseudostates in the interpreter) carry Purpose only.
- **Two comment-only changes.** In `machine-emitter.cs` a 4-line comment for EmitWouldDefer
  ("060-007 review M3: whether Dispatch would defer ...") had drifted above EmitActivitySend. It now
  sits above EmitWouldDefer in `machine-emitter.deferral.cs`. The `// ---- 060-009: submachines ----`
  section banner was dropped: the submachine files replace it.
- **Exceptions:** none. `machine-emitter.activity.cs` (450) is above the 150–400 aim because
  EmitActivityPump is a single 367-line member. Splitting it would mean editing logic, so it stays
  whole.
- **File naming:** a single dot suffix naming the concern (`machine-emitter.orthogonal-pump.cs`, not
  `machine-emitter.orthogonal.pump.cs`), following the existing `machine-emitter.orthogonal.cs`.
  `kebab-path` audit passes.

### How to validate

Smoke:
```bash
./bin/dev build
./bin/dev test
ganda repo audit
wc -l source/timewarp-ramani-generators/*.cs source/timewarp-ramani-generators/*/*.cs | sort -n | tail -3
```

Expect: the build succeeds; tests show `total: 660`, `failed: 0`; the audit prints "Repository
passes all audit checks." with `source-file-line-cap` PASS; the largest generator file is
`machine-emitter.activity.cs` at 450 lines. To re-check byte identity, build `git archive` of the
base and the branch with `-p:EmitCompilerGeneratedFiles=true
-p:CompilerGeneratedFilesOutputPath=obj/gen-check` and `cmp` the Ramani files under each
project's `obj/gen-check`.

### Review

Round 1, effort 3, roster general (Grok session 01a1b15e-6d62-7422-a53b-510ea93f46d6, 2026-11-06). Disposition: **clean**. Final counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. No findings were raised. The goal restatement matches the original task; no misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

The review compared every member of the four split types with the parent of b8e3012 (118 + 124 + 20 + 14 members, signatures and text). The only text differences are the two comment edits already recorded above. It re-ran `./bin/dev build` (succeeded), `./bin/dev test` (total 660, failed 0, skipped 0), and `ganda repo audit` (38 passed, 0 failed, including `source-file-line-cap` and `kebab-path`).

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 066-001
- 2026-11-06 implement oracle: baseline 660 tests; split 5 files into 39 files (34 new partials); build, test (660/660), generated-output diff and audit all green.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 880a4d41-a0f3-4ee6-8ae1-f2fe5b491197, max-turns 500, Done — 2026-11-06T14:57:50Z
- Review oracle: round 1, effort 3, roster general. Grok session 01a1b15e-6d62-7422-a53b-510ea93f46d6, turn cap 200. Disposition clean (0 findings). Build, 660 tests, and ganda repo audit re-run green — 2026-11-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b15e-6d62-7422-a53b-510ea93f46d6, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-06T15:10:06Z
- Installed ganda changed during this walk: was 50015920 bytes 41c825a54e209608244892d50a017b84dfe0fdf452f7b38b65df962185e124cb; now 50103216 bytes 15a6a82cc7c5bd4be233a3977c274b5d7cfdfe49aad7794ee1ca26a8b45026f9

## Review

- Round 1: Done
