# Split Ramani test files of 500+ lines

Re-homed from timewarp-taratibu task 066-007 (2026-11-06): these files moved here with
timewarp-ramani task 002; taratibu archived its copy.

## Description

Split every file below (500+ lines; counts as recorded in `.timewarp/line-cap-baseline.json`) into cohesive
files under 500 lines, with no behaviour change. Area: Ramani tests (every test keeps its name).

| Lines | File |
|------:|------|
| 501 | `tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics.cs` |

See **Split rules** below.

Delete this file's entry from `.timewarp/line-cap-baseline.json` in the same PR.

## Goal (implementer restatement)

Split `tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics.cs` (501 lines)
into cohesive `partial` files by test concern, each under 500 lines, as pure moves: no test renamed,
no assertion or fixture text changed, so generated source and test outcomes stay identical.

Acceptance criteria:

- `SubmachineDiagnostics_Given_` becomes a `partial` class over several dot-suffixed kebab-case files,
  each with `#region Purpose` (and the shared `Design` kept with the fixtures).
- Every resulting file is under 500 lines.
- The file's entry is removed from `.timewarp/line-cap-baseline.json`.
- `./bin/dev build` and `./bin/dev test` pass with the same test count as before (0 failed);
  `ganda repo audit` passes.

## Checklist

- [x] Record the test count before (`./bin/dev test`)
- [x] Split `tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics.cs`
- [x] Every resulting file under 500 lines (exceptions recorded with reason)
- [x] `./bin/dev build`, `./bin/dev test` (same count, 0 failed), `ganda repo audit`

## Results

`SubmachineDiagnostics_Given_` is now a `public partial class` over three files in
`tests/timewarp-ramani-tests/generator/`, split by test concern as pure line moves (no test renamed,
no fixture or assertion text changed):

| Lines | File | Concern |
|------:|------|---------|
| 208 | `ramani-generator.submachine-diagnostics.cs` | Purpose, Design, `[TestTag]`, module initializer, shared fixtures (`Child`, `Parent`, `Source`) and helpers, the clean pair, three levels, definition-hash tests (4 tests) |
| 178 | `ramani-generator.submachine-diagnostics.connection-points.cs` | SM017, SM018, SM021, SM023 Build rules, SM003, SM001 (13 tests) |
| 136 | `ramani-generator.submachine-diagnostics.scope.cs` | SM025 out-of-scope features, `HistoryHolder` fixture, deep/shallow history, SM022 containment (6 tests) |

- Test count: before 660 total (481 in timewarp-ramani-tests; 23 methods in this class), after 660
  total (481; 4 + 13 + 6 = 23), 0 failed.
- Move check: sorted non-blank lines of the old class body (lines 22–501) are a subset of the new
  files; the only added lines are the per-file `#region Purpose` headers, `namespace`, and the
  `partial` class wrappers.
- `.timewarp/line-cap-baseline.json`: removed the entry for this file.
- No exceptions: every resulting file is under 500 lines.
- Decision: the `Design` region describes the shared Child/Parent fixtures, so it stays with them in
  the main file; each partial's Purpose points back there.
- Gates: `./bin/dev build` passed; `./bin/dev test` 660/660; `ganda repo audit` passed all checks
  (`source-file-line-cap`: no C# file exceeds the cap). No audit fixes were needed.

### How to validate

Smoke:

```bash
./bin/dev test
wc -l tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics*.cs
ganda repo audit
```

Expect: test summary `total: 660`, `failed: 0`; each of the three files under 500 lines (208, 178,
136); audit prints "Repository passes all audit checks." with `source-file-line-cap` PASS.

### Review

Round 1, effort 2, roster general (Grok session 01a1b179-28f5-72e1-9bea-550e415efbe9, 2026-11-06). Disposition: **clean**. Final counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. No findings were raised. The goal restatement matches the original task; no misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

The review compared the parent class body of de30872 with the three partials (413 non-blank lines, 23 test names, no executable line changed). It re-ran `./bin/dev build` (succeeded, 0 warnings, 0 errors), `./bin/dev test` (total 660, failed 0, skipped 0), and `ganda repo audit` (38 passed, 0 failed, 1 skipped, including `source-file-line-cap` and `kebab-path`).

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

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 066-007
- Implemented 2026-11-06 (implementer-claude, ganda task work): split into 3 partial files, gates green
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8206ef38-0be8-4f22-99bc-d2590c71be9a, max-turns 500, Done — 2026-11-06T15:27:05Z
- Review oracle: round 1, effort 2, roster general. Grok session 01a1b179-28f5-72e1-9bea-550e415efbe9, turn cap 120. Disposition clean (0 findings). Build, 660 tests, and ganda repo audit re-run green — 2026-11-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b179-28f5-72e1-9bea-550e415efbe9, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-11-06T15:33:24Z

## Review

- Round 1: Done
