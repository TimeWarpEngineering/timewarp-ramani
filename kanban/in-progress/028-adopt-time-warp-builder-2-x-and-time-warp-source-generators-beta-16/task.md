# Adopt TimeWarp.Builder 2.x and TimeWarp.SourceGenerators beta.16

## Description

`ganda repo audit` (`package-pin-currency`) flags two pins as behind, and `ganda repo audit --fix` bumps both, but the bumps do not build:

- `TimeWarp.Builder` `2.1.0-beta.1` targets only `net11.0`. Every Ramani library targets `net10.0;net11.0`, so restore fails with NU1202 on the `net10.0` leg (library pin, currently `1.0.0`).
- `TimeWarp.SourceGenerators` `1.0.0-beta.16` depends on `Microsoft.CodeAnalysis.CSharp` `>= 5.12.0`. `Directory.Packages.props` pins Roslyn `4.14.0`, so `timewarp-ramani-tests` and `timewarp-ramani-classes-tests` fail with NU1605 (package downgrade). The dev-only pin is currently `1.0.0-beta.11`.

Task 023 (Pele bump) found this and added `package-pin-currency.hold` entries for both packages under `[ganda.audit]` in `.editorconfig`, naming this task. Remove those holds when this task lands.

## Goal (implementer restatement)

Bring `TimeWarp.Builder` and `TimeWarp.SourceGenerators` to their newest releases, so `package-pin-currency` passes with no
hold that exists only because of the task 023 build breaks.

State at claim (2026-11-16): task 030 already landed `TimeWarp.SourceGenerators` 1.0.0-beta.16. To clear NU1605 it added
`VersionOverride="5.12.0"` for `Microsoft.CodeAnalysis.CSharp` in the two test projects. It kept the central Roslyn pin at
4.14.0 on purpose (the generator floor) and dropped the task 023 holds. What is left is `TimeWarp.Builder`: it sits at 1.1.0
behind a task 030 hold, because 2.1.0-beta.1 ships only `lib/net11.0`.

Decision (step 1): drop `net10.0` from the Ramani libraries. Do not ask TimeWarp.Builder for a net10.0 target. Builder
dropped net10.0 on purpose (`92d2749` "build!: target net11.0 only", 2026-11-10, ".NET 11 is GA"). The org consumers of
Ramani (Amuru, Ganda) target net11.0 only. Ramani is still `1.0.0-beta.x`, and task 029 already did the same for the Blazor library.

Decision (step 2): leave `Microsoft.CodeAnalysis.CSharp` at 4.14.0 for the generators, as task 030 recorded. The test
projects already take 5.12.0 through `VersionOverride`, so nothing breaks. The generators need no newer Roslyn API.

Acceptance:

- The six multi-targeted libraries (`timewarp-ramani`, `-classes`, `-classes-pele`, `-interactions`, `-pele`,
  `-taratibu`) target `net11.0` only. `samples/ramani-aot-host` moves from `net10.0` to `net11.0`, since it references them.
- `TimeWarp.Builder` is at 2.1.0-beta.1. The task 030 `package-pin-currency.hold` for it is gone. No task 023 holds remain.
- CI no longer installs the 10.0.x runtime that only the net10.0 legs needed.
- Added 2026-11-16 (Steve): both generator projects (`timewarp-ramani-generators`, `timewarp-ramani-classes-generators`)
  target `net11.0`, not `netstandard2.0`. Visual Studio loading is not a goal. The `IsExternalInit` polyfills go away,
  and the two library csproj files pack the generator DLL from the `net11.0` output path. The packages still carry
  `analyzers/dotnet/cs/*.Generators.dll`.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

## Steps

1. Decide the `net10.0` story for `TimeWarp.Builder` 2.x: drop `net10.0` from the Ramani libraries, or ask for a `net10.0` target in the TimeWarp.Builder repo (file a task there; do not work it from here).
2. Move `Microsoft.CodeAnalysis.CSharp` to `5.12.0` or later where it is safe. Check that the Ramani source generators still load in the SDK compiler that builds this repo, since an analyzer cannot reference a newer Roslyn than the compiler running it.
3. Bump both pins and delete their `package-pin-currency.hold` entries.

## Checklist

- [x] `TimeWarp.Builder` at the latest release, or a hold with a new reason
- [x] `TimeWarp.SourceGenerators` at the latest release, or a hold with a new reason
- [x] `package-pin-currency.hold` entries from task 023 removed
- [x] `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass

- [x] Generator projects (`timewarp-ramani-generators`, `timewarp-ramani-classes-generators`) target `net11.0`, not `netstandard2.0`

## Session

- Created: 302178 (2026-11-15), filed from task 023's audit gate (2026-11-16)
- Implement oracle (claude-opus-5-5, ganda task work), 2026-11-16: merged origin/master. Dropped net10.0 from the six
  libraries and the AOT host. Builder 2.1.0-beta.1, central Roslyn 5.12.0. Removed the task 030 Builder hold, the
  test-project `VersionOverride`s, and the CI 10.0.x install.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T19:48:11Z
- Review oracle: grok session `01a1e0c0-e221-7bd0-a055-967e9ffb7f83` (grok, model grok-4.7), 2026-11-16, effort 1, roster general, max-turns 80. Disposition clean. No product findings.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e0c0-e221-7bd0-a055-967e9ffb7f83, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-15T19:52:03Z
- Review oracle (round 2): grok session `01a1e0c8-5abb-7151-af77-40a767851ca3` (grok, vendor xai, model grok-4.7), 2026-11-16, effort 1, roster general, max-turns 80. Disposition clean. No product findings.

- Implement oracle (claude-opus-5-5, ganda task work), 2026-11-16, second pass: merged origin/master. Moved both
  generator projects to net11.0, deleted the two `IsExternalInit` polyfills, and pointed the pack `None` items at
  `bin/$(Configuration)/net11.0/`. RS1041 now warns on both generators. It is left visible and not suppressed (see Results).
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T19:56:20Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e0c8-5abb-7151-af77-40a767851ca3, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-15T20:01:13Z

## Review

- Round 1: Done
- Round 2: Done
## Notes

Found by `ganda repo audit --fix` on task 023's branch, 2026-11-16. The other pins that fix bumped (Amuru, Build.Tasks, Jaribu, Nuru, Taratibu, Terminal) built and passed tests and landed with 023.

## Results

### What changed

- **net10.0 dropped (step 1).** `timewarp-ramani`, `-classes`, `-classes-pele`, `-interactions`, `-pele`, and `-taratibu`
  went from `<TargetFrameworks>net10.0;net11.0</TargetFrameworks>` to `<TargetFramework>net11.0</TargetFramework>`.
  `samples/ramani-aot-host` (project references to `timewarp-ramani` and `-pele`) went from `net10.0` to `net11.0`. Why:
  - TimeWarp.Builder dropped net10.0 on purpose in `92d2749` ("build!: target net11.0 only", 2026-11-10).
  - The org consumers of Ramani (Amuru, Ganda) are net11.0 only.
  - Ramani is still `1.0.0-beta.x`, and task 029 made the same call for the Blazor library.

  No task was filed in timewarp-builder.
- **`TimeWarp.Builder` 1.1.0 → 2.1.0-beta.1.** The task 030 `package-pin-currency.hold` in `.editorconfig` is gone, and
  `[ganda.audit]` is now empty. The task 023 holds were already gone (task 030). The code needed no changes: the build
  is clean on 2.x.
- **`Microsoft.CodeAnalysis.CSharp` 4.14.0 → 5.12.0 (step 2).** The 11.0.100 SDK compiler is Roslyn
  `5.12.0-1.26529.118`. Ramani now requires net11.0, so every consumer builds with that compiler or a newer one. The
  generators now compile against 5.12.0 (they target `net11.0`; see the second pass below). They still load and run in this SDK: CM004 still fires from the
  `abstract-leaf.cs` conformance fixture, and there is no CS9057. The props comment now gives the new floor and its reason.
  The two task 030 `VersionOverride="5.12.0"` lines in `timewarp-ramani-tests` and `timewarp-ramani-classes-tests` are
  gone, because the central pin now matches.
- **`TimeWarp.SourceGenerators`** was already at 1.0.0-beta.16, the latest (task 030). No change.
- **CI.** `.github/workflows/workflow.yml` Setup .NET now installs only `11.0.x`. The `10.0.x` runtime was only for the
  net10.0 legs.
- **Generators on net11.0 (second pass, Steve 2026-11-16).** `timewarp-ramani-generators` and
  `timewarp-ramani-classes-generators` went from `netstandard2.0` to `net11.0`. The `polyfills/is-external-init.cs`
  files are gone, since net11.0 ships `IsExternalInit`. `timewarp-ramani.csproj` and `timewarp-ramani-classes.csproj`
  now pack the generator DLL from `bin/$(Configuration)/net11.0/`. The generator csproj comment and the
  `generator-model-validator.cs` Design note no longer say netstandard2.0.
  - **RS1041** ("compiler extension should not be implemented in an assembly with target framework '.NET 11.0'") now
    warns once per generator. That is the cost of the decision Steve made: the .NET 11 SDK compiler (net11.0 host) loads
    them, and VS/.NET Framework hosts are not a goal. The warning is left visible. The repo bans a
    `NoWarn`/`.editorconfig` downgrade without owner sign-off (Nuru's analyzer project carries `NoWarn RS1041` for the
    same reason). If Steve wants it silenced, he can add a `NoWarn` with a reason in a follow-up.
  - The generators still run: CM004 still fires from `abstract-leaf.cs`, the 759 tests (generator snapshot and
    conformance tests among them) pass, and `verify-samples` passes.
- `ganda nuget outdated`: 0 outdated (before: Roslyn 4.14.0 → 5.12.0).
- Release note: dropping a TFM breaks consumers. The packages stay at `1.0.0-beta.24` here, and the next release bump
  should say that Ramani is now net11.0 only. `./bin/dev pack` produces `lib/net11.0` only, and the nuspec depends on
  `TimeWarp.Builder 2.1.0-beta.1`.

### Gates

| Gate | Command | Result |
|---|---|---|
| Build | `./bin/dev build` | Build succeeded, 0 errors. 3 warnings: CM004 from the intentional `abstract-leaf.cs` conformance fixture, and RS1041 on each generator (net11.0 target, see above). |
| Test | `./bin/dev test` | Passed: total 759, failed 0, succeeded 759, skipped 0 |
| Audit | `ganda repo audit` | Exit 0, "Repository passes". 44 pass, 1 skip. `package-pin-currency` passes with no holds. One advisory warning: `vscode-window-icon` (`.vscode/settings.json` is gitignored and per-machine, as task 030 also noted). |
| Extra | `./bin/dev verify-samples`, `./bin/dev pack` | Samples verified. Packages have `lib/net11.0` only. `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` still carry `analyzers/dotnet/cs/*.Generators.dll`. |

### How to validate

**Smoke**

```bash
grep -rn "TargetFramework" source/*/*.csproj samples/*/*.csproj
grep -E 'CodeAnalysis\.CSharp|TimeWarp\.(SourceGenerators|Builder)"' Directory.Packages.props
grep -n "VersionOverride" tests/*/*.csproj; grep -n "package-pin-currency" .editorconfig
./bin/dev build
./bin/dev test
ganda repo audit
```

**Expect**

- Every library, generator, and sample targets `net11.0`. No `net10.0` or `netstandard2.0` anywhere outside `kanban/`.
- Pins: CSharp 5.12.0, SourceGenerators 1.0.0-beta.16, Builder 2.1.0-beta.1. No `VersionOverride`, no
  `package-pin-currency.hold`.
- Build: 0 errors (warnings: CM004 fixture and RS1041 on both generators). Tests: 759 passed.
- `./bin/dev pack`: `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` packages contain `analyzers/dotnet/cs/*.Generators.dll`. Audit: exit 0, `package-pin-currency` PASS.

### Review

- Round 1, effort 1, roster general (grok session `01a1e0c0-e221-7bd0-a055-967e9ffb7f83`). No findings.
- Round 2, effort 1, roster general (grok session `01a1e0c8-5abb-7151-af77-40a767851ca3`). Re-read the branch after the generator `net11.0` pass. No findings.
- Counts (round 2, final): bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0.
- Disposition: clean. No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Round 1 stays under `review/round-1/`.
- The restatement misread is under `## Learnings`. The diff follows the original task. Gates in this section were not re-run.

## Learnings

- Misread: `## Goal (implementer restatement)` Decision (step 2) said leave the central `Microsoft.CodeAnalysis.CSharp` pin at 4.14.0, because task 030 had kept that floor and the test projects already overrode 5.12.0. The original task step 2 says move that pin to 5.12.0 or later where it is safe, and check that the generators still load. The diff follows the original step (central pin 5.12.0, test `VersionOverride`s removed). The restatement acceptance bullets do not require the 4.14.0 pin. why: review round 1, 2026-11-16
- Round 2 re-checked the same restatement. Decision (step 2) still says leave the pin at 4.14.0. The diff still follows the original step. The generator `net11.0` acceptance bullets match the second pass. No new misread. why: review round 2, 2026-11-16

- Steve 2026-11-16: also move both source-generator projects from `netstandard2.0` to `net11.0`. Visual Studio loading is not a goal; every other TimeWarp generator already targets net11.0. Do this in this task, before review closes.
