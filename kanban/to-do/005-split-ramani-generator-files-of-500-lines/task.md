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

## Checklist

- [ ] Record the test count before (`./bin/dev test`)
- [ ] Split `source/timewarp-ramani-generators/emitters/machine-emitter.cs`
- [ ] Split `source/timewarp-ramani-generators/interpreter/machine-interpreter.cs`
- [ ] Split `source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal.cs`
- [ ] Split `source/timewarp-ramani-generators/emitters/mermaid-emitter.cs`
- [ ] Split `source/timewarp-ramani-generators/ramani-generator.cs`
- [ ] Every resulting file under 500 lines (exceptions recorded with reason)
- [ ] `./bin/dev build`, `./bin/dev test` (same count, 0 failed), `ganda repo audit`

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

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 066-001
