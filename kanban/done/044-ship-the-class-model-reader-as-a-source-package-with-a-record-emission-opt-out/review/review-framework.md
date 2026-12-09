# Review framework — task 044

**Date:** 2026-12-09
**Host task:** kanban/in-progress/044-ship-the-class-model-reader-as-a-source-package-with-a-record-emission-opt-out/
**Diff scope:** branch `task/044-ship-the-class-model-reader-as-a-source-package` vs `master` (commits `214bd4b`, `d99f67f`, `74ff912`). Product diff is the class-model reader source package, `.Records(RecordEmission)`, generator skip, tests, and readmes. Ahead 3, behind 1 (`a5837d1` land kanban 044, 0 lines).
**Plan / brief:** Ship `TimeWarp.Ramani.Classes.Generators.Sources` (contentFiles, internal, one interpreter with Ramani's generator) and `.Records(RecordEmission.Off)`, read from the chain before emission, with a test that no second type is emitted. Untyped operations (G4) stay out.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** implementer claude `f94575b4-d66e-450f-97f5-803a152cade0`; reviewer grok `01a258de-aff3-7b13-a803-e78c8535cba3`

## Budget (by-diff)

- Lines changed: 129
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-09
**Diff scope:** delta since round 1, `74ff912..HEAD` (fix `bf5d838`, land `b825275`). Product files: `class-model-diagnostics.cs` (`#pragma warning disable RS2008`), `timewarp-ramani-classes-generators.csproj` (RS2008 left `NoWarn`), `.timewarp/suppression-baseline.json`, and the design comment in `tests/timewarp-ramani-classes-tests/builder/record-emission.cs`. The Budget section above is this round's by-diff budget (129 lines, effort 1, general, turn cap 80). The header above it is round 1's scope.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session ID:** reviewer grok `01a258eb-44ed-7793-843c-44db850a202f`
