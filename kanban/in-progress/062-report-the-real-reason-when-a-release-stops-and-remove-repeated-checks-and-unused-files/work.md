## Session

- Implementation on 2026-12-27 in the task 062 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:04:47Z
- Review oracle round 1: general, effort 1, Claude (model claude-opus-5-6), turn cap 80. Reviewed 42ccb1bf96d96411d5e3a097d9b6fe110c9d0952. Disposition accepted-exceptions. 2026-12-27
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 30941f2c-9731-4433-a902-3db78c6bdcf5, max-turns 80, artifacts verdict.json, disposition.md — 2026-12-26T22:06:16Z

## Goal (implementer restatement)

Report the real reason when a release stops, and remove repeated checks and unused files.

- RR-hosts-03: Use `CheckVersionAbort.FormatAbortReason`, so a failed lookup no longer says "version already released".
- RR-hosts-08: Delete `AssertNuGetOrgPush` and the second scan for unexpected packages. Keep the id guard in `AssertPublicNupkg`, which reads the package contents.
- RR-hosts-09: Delete `oracle-ci-fix-1-20261207t003000691z.prompt.md`.
- Delete `tools/dev-cli/source/Directory.Build.props`.
- Ignore `oracle-*.prompt.md` next to `oracle-*.log`.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Confirmed the findings against the claim. DevCli 4.0.0-beta.31 exposes both handler properties and compares the full filename set in Step 5. The removed props file had no project beneath it. The push uses the nuget.org constant directly.

## Results

The release workflow now reports why the version check stopped, including failed feed lookups and already published versions. Step 5 checks the downloaded package set once. Before any push, the workflow still validates every package ID and archive. Removed an unused props file and a generated prompt, and ignored future oracle prompts.

### How to validate

- Smoke — Pass `NuGetOrgLookupFailed`, `GitHubPackagesUnreadable` and `AlreadyReleased` to the pinned formatter. Check a mismatched package set and call `AssertPublicNupkg` with an unlisted ID and a nonexistent path.
- Expect — Each outcome names its cause. The mismatch reports both missing and unexpected files. The ID guard refuses the package before opening the archive.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed with 283 warnings and 0 errors.
- No test files under `tests/` reference `WorkflowCommand`, `PublicPackagePublish` or `CheckVersionAbort`. A temporary `dotnet run --file tools/dev-cli/ramani062-smoke.cs` passed the checks above and was removed. No release ran.
- `git check-ignore -v --no-index oracle-ci-fix-1-20261207t003000691z.prompt.md` matched the new rule.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 2 warnings (`build-code-style` and `written-paths`).

### Review disposition

Round 1 (general, effort 1) ended as accepted-exceptions: 0 bugs, 0 suggestions, 1 nit; 0 open, 0 fixed, 1 wontfix. The goal restatement matches the task.

- M1 (nit, wontfix): the Design region of `tools/dev-cli/endpoints/workflow-command.release-publish.cs` still says an unexpected nupkg is refused before any push. That is true of the release, but Step 5 in `workflow-command.release.cs` now does it, not this file. Correct the sentence the next time the file changes.

See `review/review-framework.md` and `review/disposition.md`. The host writes `review/round-1/`.
