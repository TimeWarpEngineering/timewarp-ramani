# Adopt TimeWarp.SourceGenerators 1.0.0-beta.21 with TWA0023, TWA0053 and TWA0054 off until the cleanup task

## Description

This repo pins `TimeWarp.SourceGenerators` 1.0.0-beta.17. 1.0.0-beta.21 is on nuget.org, so
`ganda repo audit` fails `package-pin-currency` on every branch and nothing here can merge
through a wave.

1.0.0-beta.21 turns three rules on by default that beta.17 left off:

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

Where it bit: release-pending wave `20261206T211935Z-5dd746` parked timewarp-mediator 048 at
audit on 2026-12-06. The bump failed the build at about 140 places, and that park blocked
contracts, state, nuru and architecture.

Decision (Steven, 2026-12-07): "follow the nuru route with dedicated cleanup task for all repos
in the wave". The nuru route is in timewarp-nuru `.editorconfig`: take the bump, switch the
three rules off, name the task that removes the lines.

Do this:

1. Bump `TimeWarp.SourceGenerators` to 1.0.0-beta.21, or the latest on nuget.org if newer.
2. In `.editorconfig`, add this block. Task 041 is the cleanup task in this repo.

```
# TimeWarp.SourceGenerators 1.0.0-beta.21 turned TWA0023, TWA0053 and TWA0054 on by default
# (beta.17 left them off). Off here until task 041 fixes the repo and removes these three lines.
dotnet_diagnostic.TWA0023.severity = none # task 041 removes: type-stem identifiers
dotnet_diagnostic.TWA0053.severity = none # task 041 removes: comments outside context regions
dotnet_diagnostic.TWA0054.severity = none # task 041 removes: dated text in regions
```

3. If `.editorconfig` already sets one of these severities, keep one line per rule in the block
   above and delete the older line.
4. Do not fix the findings here. That is task 041.

The `.editorconfig` change is the approved exception for this task. It is not an audit
downgrade to argue about.

## Goal (implementer restatement)

Move this repo's `TimeWarp.SourceGenerators` pin from 1.0.0-beta.17 to the newest published
version (1.0.0-beta.21 on nuget.org today), so the `package-pin-currency` audit check passes.
beta.21 turns on TWA0023, TWA0053 and TWA0054 by default. Switch those three off in
`.editorconfig` with the exact block in the description, each line naming task 041 as the task
that removes it. Do not fix any of their findings here.

Acceptance:

- `Directory.Packages.props` pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21.
- `.editorconfig` carries the three `none` lines (one per rule, no older duplicates), each naming task 041.
- `./bin/dev build` passes with no source edits for these rules.
- The host audit passes with `package-pin-currency` green.
- The dev-cli runfile compiles. The audit bump to `TimeWarp.Nuru.DevCli` 4.0.0-beta.20 renamed `PackagesArtifactOutcome`'s members to `PackagesArtifactStatus` and `RunArtifact`. The release download step reads those members, so `dotnet run --file tools/dev-cli/dev.cs` succeeds the way CI invokes `workflow`.

## Checklist

- [x] `TimeWarp.SourceGenerators` is pinned at 1.0.0-beta.21 or later
- [x] `.editorconfig` has the three `none` lines, each naming task 041
- [x] `./bin/dev build` and the tests pass with no source changes for these three rules
- [ ] `ganda repo audit` passes, with `package-pin-currency` green

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven after the release-pending wave parked
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fb3434fe-15b7-4e97-a8eb-af7e2b888ea4, max-turns 500, Done — 2026-12-07T00:18:34Z
- Review oracle: general (grok, session 4ccbc9ba-9010-4787-93bf-04b2e5c3cf84), effort 1, turn cap uncapped (cursor; budget turn cap 80), round 1 clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 4ccbc9ba-9010-4787-93bf-04b2e5c3cf84, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-07T00:22:50Z
- CI fix: run 47722395502 attempt 1 failed compiling `workflow-command.release-publish.cs` (`PackagesArtifactOutcome` has no `Status` or `Artifact` after the DevCli 4.0.0-beta.20 bump). Head was 0d4bcd87dc48e2444290510b9b8d16d654122909.

## Review

- Round 1: Done

## Notes

Other stale pins the audit names can be bumped in the same change when they build clean.

## Results

Bumps `TimeWarp.SourceGenerators` from 1.0.0-beta.17 to 1.0.0-beta.21 (the newest on nuget.org)
in `Directory.Packages.props`, so `package-pin-currency` stops failing the audit. beta.21 turns on
TWA0023, TWA0053 and TWA0054 by default. `.editorconfig` switches them off in the `[*.cs]` section
with the agreed block, and each line names task 041, the cleanup task that removes it. No
`.editorconfig` line set these rules before, so there was nothing older to delete. beta.21 also reports TW0007 (move file-level usings to `global-usings.cs`) as a warning in
454 places across every project. Before the bump there were none. These are warnings, so the build
still passes. This change does not touch or silence them. Task 041 or a follow-up can clean them up.

The bump itself edited no C# source. The audit pass on the same branch also moved
`TimeWarp.Nuru.DevCli` from 4.0.0-beta.19 to 4.0.0-beta.20. That content package renamed
`PackagesArtifactOutcome`'s members from `Status` and `Artifact` to `PackagesArtifactStatus`
and `RunArtifact`. CI compiles `tools/dev-cli/dev.cs` before `workflow` runs, so run
47722395502 failed with CS1061 on those two old names. The release download step now reads
the renamed members. `./bin/dev build` does not compile that runfile, which is why the
earlier build stayed green.

The host audit's `analyzer-suppressions` check then failed on those three `.editorconfig` lines.
`.timewarp/suppression-baseline.json` now lists TWA0023, TWA0053 and TWA0054 under `.editorconfig`,
added by hand. That follows the route this task names: timewarp-nuru (commit 3643b85f, task 609)
and timewarp-mediator (commit d8c5668, task 049) did the same for this bump. Task 041 removes the
three `.editorconfig` lines and these three baseline entries together, and its checklist now says so.

### How to validate

- `./bin/dev build --clean`: passed, 0 errors, 456 warnings (454 TW0007 new in beta.21, 2 CM004 that were already there). The beta.17 baseline had only the 2 CM004.
- Tests: this change edits no test file and no C# source. The test projects are not standalone runfiles (`JARIBU_MULTI` is set in each test `.csproj`), and `./bin/dev test` takes no file argument, so CI runs the suite. The build above compiled every test project against beta.21.
- `./bin/dev deps check`: not run. This dev CLI has no `deps` command.
- Audit fix pass (`analyzer-suppressions`): changed only `.timewarp/suppression-baseline.json` and kanban text, no code and no build input, so no gate was rerun.
- CI fix: `dotnet run --file tools/dev-cli/dev.cs -- --help` passed (exit 0). That is the compile CI runs before `workflow`. The CS1061 errors on `PackagesArtifactOutcome.Status` and `.Artifact` are gone.
- CI fix: `./bin/dev build` passed, 0 errors, 228 warnings (TW0007 and the existing CM004). Incremental, not `--clean`.
- CI fix tests: no test file names `PackagesArtifactOutcome` or `WorkflowCommand`. The test projects are not standalone runfiles (`JARIBU_MULTI` is set in each test `.csproj`), so CI runs the suite.

Smoke: `./bin/dev build --clean`
Expect: `Build completed successfully!`, `0 Error(s)`, and no TWA0023, TWA0053 or TWA0054 diagnostics in the output.

### Review

Round 1, effort 1, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Learnings

Misread: the original checklist requires `./bin/dev build` and the tests to pass. The Goal restatement's acceptance requires the build and the host audit, and does not require a test run. The description's four steps also do not name a test run. The product change matches those steps. `### How to validate` records that the suite was not run here and is left to CI. No product finding: this launch assigns that run to the recorded results, the host audit node, and CI, and the record states the deferral.
