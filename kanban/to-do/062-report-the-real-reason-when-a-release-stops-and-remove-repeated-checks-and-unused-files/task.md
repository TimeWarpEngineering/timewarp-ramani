# Report the real reason when a release stops, and remove repeated checks and unused files

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-03:** A failed version lookup stops the release with "version already released".
- [ ] **RR-hosts-08:** The release job checks the same package facts more than once.
- [ ] **RR-hosts-09:** Two committed files have no use.

## What to do

- **Change:** use `CheckVersionAbort.FormatAbortReason`, so a failed lookup no longer says "version already released".
- **Delete:**
  - the second `AssertNuGetOrgPush` call and the second scan for unexpected packages; keep the id guard in `AssertPublicNupkg`
  - `oracle-ci-fix-1-20261207t003000691z.prompt.md` and `tools/dev-cli/source/Directory.Build.props`
- **Also:** ignore `oracle-*.prompt.md`.

## Findings

### RR-hosts-03

- **Where:** `D/endpoints/workflow-command.release.cs:128-132`. Every failure of the version check uses that one text.
- **Fix:** use `CheckVersionAbort.FormatAbortReason(checkVersionHandler.LastCheckVersionOutcome, …)`. The pinned package already has it, and nuru, architecture, multiavatar, state and terminal call it.

### RR-hosts-08

- **Where:** `D/endpoints/public-package-publish.cs:119-139`; `D/endpoints/workflow-command.release-publish.cs:126-162`.
- **Fix:** delete `AssertNuGetOrgPush` and the second unexpected-package check. Keep `AssertPublicNupkg`, which reads the package contents.

### RR-hosts-09

- **Fix:** delete both. `.gitignore:441` ignores `oracle-*.log`, so add `oracle-*.prompt.md` next to it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T3 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
