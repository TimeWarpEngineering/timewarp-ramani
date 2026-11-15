# Bump CodeAnalysis.Analyzers, TimeWarp.SourceGenerators, and TimeWarp.Builder

## Description

`ganda nuget outdated` (2026-11-16) lists these non-framework bumps in `Directory.Packages.props`:

| Package | Current | Available | Use |
|---|---|---|---|
| Microsoft.CodeAnalysis.Analyzers | 3.11.0 | 5.12.0 | dev-only, generator project analyzers |
| TimeWarp.SourceGenerators | 1.0.0-beta.11 | 1.0.0-beta.16 | dev-only |
| TimeWarp.Builder | 1.0.0 | 1.1.0 | library, referenced by timewarp-ramani, -classes, -interactions |

`Microsoft.CodeAnalysis.CSharp` 4.14.0 also shows 5.12.0 but is excluded on purpose: the generator's Roslyn reference sets the minimum compiler a consumer must have to load it, and the props comment already says the consumer's compiler supplies it at run time. Leave it unless a Roslyn API is needed.

## Goal (implementer restatement)

Move three dev/library packages in `Directory.Packages.props` to their current releases:
`Microsoft.CodeAnalysis.Analyzers` 3.11.0 → 5.12.0, `TimeWarp.SourceGenerators` 1.0.0-beta.11 → 1.0.0-beta.16,
and `TimeWarp.Builder` 1.0.0 → 1.1.0. Leave `Microsoft.CodeAnalysis.CSharp` at 4.14.0 and say in its props
comment that the pin is deliberate (task 030).

Acceptance:

- The three versions are bumped; any new analyzer diagnostics in the generator projects are fixed, not suppressed.
- Pele's beta.16 bump and Builder 1.1.0 changes are checked for anything Ramani must follow.
- The `Microsoft.CodeAnalysis.CSharp` comment names the deliberate pin and this task.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

## Steps

1. Bump the three versions. If `Microsoft.CodeAnalysis.Analyzers` 5.x raises new analyzer diagnostics in the generator projects, fix them rather than suppress.
2. Pele took `TimeWarp.SourceGenerators` beta.16 in its task 041; check that repo's PR for anything the bump required.
3. Review `TimeWarp.Builder` 1.1.0 release notes for behavior changes in the public surface Ramani exposes through its builders.
4. `./bin/dev build`, `./bin/dev test`, `ganda repo audit`.
5. Add a short note to the `Microsoft.CodeAnalysis.CSharp` comment in `Directory.Packages.props` stating the pin is deliberate and names this task, so `ganda nuget outdated` readers know why.

## Checklist

- [x] Analyzers 5.12.0, SourceGenerators 1.0.0-beta.16, Builder 1.1.0
- [x] New analyzer findings fixed, none suppressed
- [x] CodeAnalysis.CSharp pin documented
- [x] Build, tests, audit green

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-16)
- Implement oracle (claude-opus-5-5, ganda task work), 2026-11-16: bumps, test-project Roslyn override, TWA0004 Purpose regions, audit hold refresh.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T18:53:36Z
- Reviewer: Grok session 01a1e08e-e894-7a93-856d-3d09536b199c (2026-11-16). Effort 1, roster general. Round 1 disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e08e-e894-7a93-856d-3d09536b199c, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-15T19:01:11Z

## Review

- Round 1: Done

## Notes

Sibling task 029 handles net11.0 and the ASP.NET Core Components 11.0.0 move.

## Results

### What changed

- `Directory.Packages.props`: `Microsoft.CodeAnalysis.Analyzers` 3.11.0 → 5.12.0, `TimeWarp.SourceGenerators`
  1.0.0-beta.11 → 1.0.0-beta.16, `TimeWarp.Builder` 1.0.0 → 1.1.0. The `Microsoft.CodeAnalysis.CSharp` comment now
  says the 4.14.0 pin is deliberate (task 030) and that the generator only moves when it needs a newer Roslyn API.
- `TimeWarp.SourceGenerators` beta.16 declares `Microsoft.CodeAnalysis.CSharp >= 5.12.0` for net11.0. The two test
  projects that reference Roslyn directly (`timewarp-ramani-tests`, `timewarp-ramani-classes-tests`) then hit NU1605
  against the 4.14.0 pin. They now use `VersionOverride="5.12.0"`, with a comment saying why. The generator projects (netstandard2.0, which get
  no dependency group) stay compiled against 4.14.0. This override is not a warning suppression.
- Analyzers 5.12.0 raised no new diagnostics in either generator project.
- The beta.16 generators raise TWA0004 (no `#region Purpose`) on seven `global-usings.cs` files. Each file now has a one-line Purpose region,
  as Pele did in its PR 9 (https://github.com/TimeWarpEngineering/timewarp-pele/pull/9; Pele is on beta.14, and
  needed nothing else).
- `TimeWarp.Builder` 1.1.0 release notes: net10.0 + net11.0 multi-target, pin and release plumbing only. It has no public API
  or behavior change, so Ramani's builders are unaffected.
- `.editorconfig` `[ganda.audit]`: task 023 held both pins at their old versions. Those holds are replaced by one Builder hold at
  1.1.0, because `TimeWarp.Builder` 2.1.0-beta.1 still ships only `lib/net11.0` and Ramani also targets net10.0.
  The SourceGenerators hold is gone.
- Left alone: NU1902 on `Microsoft.Extensions.Validation` 11.0.0-rc.3, which comes in through the RC ASP.NET Components pin (sibling task 029).
  Also left alone: the audit warning `vscode-window-icon`, because `.vscode/settings.json` is gitignored and per-machine.

### Gates

| Gate | Command | Result |
|---|---|---|
| Build | `./bin/dev build` | Build succeeded, 0 errors; warnings only NU1902 (pre-existing, task 029) |
| Test | `./bin/dev test` | Passed: total 759, failed 0, succeeded 759, skipped 0 |
| Audit | `ganda repo audit` | First run failed `package-pin-currency` on the stale 023 holds, then Builder 2.1.0-beta.1. After the hold refresh, the rerun exits 0. One warning remains, `vscode-window-icon` (local, gitignored). |

### How to validate

**Smoke**

```bash
grep -E 'CodeAnalysis\.(Analyzers|CSharp)|TimeWarp\.(SourceGenerators|Builder)"' Directory.Packages.props
grep -n VersionOverride tests/*/*.csproj
./bin/dev build
./bin/dev test
ganda repo audit
```

**Expect**

- Pins: Analyzers 5.12.0, CSharp 4.14.0 (comment names task 030), SourceGenerators 1.0.0-beta.16, Builder 1.1.0.
- Two test projects override `Microsoft.CodeAnalysis.CSharp` to 5.12.0. No other `VersionOverride`.
- Build: 0 errors, no TWA0004. Tests: 759 passed, 0 failed. Audit: exit 0.

### Review disposition

- Rounds: 1. Roster: general. Effort: 1.
- Counts: bug 0, suggestion 0, nit 0. Open 0, fixed 0, wontfix 0.
- Disposition: clean. No wontfix and no escalation.
- The restatement matches the original task. No misread under Learnings.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
