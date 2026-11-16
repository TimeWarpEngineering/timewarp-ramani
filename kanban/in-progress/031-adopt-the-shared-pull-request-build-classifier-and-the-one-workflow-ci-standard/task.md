# Adopt the shared pull request build classifier and the one-workflow CI standard

## Description

Bring timewarp-ramani to the org CI standard (ganda 476 / 479 / 565 / 587, audited by ganda 655): `workflow.yml` has
no `paths` / `paths-ignore` filter on `pull_request`, so every pull request reports `CI`, and `dev workflow`
calls the shared classifier `PullRequestBuildClassifier` from `TimeWarp.Nuru.DevCli` 4.0.0-beta.15
(timewarp-nuru 595) to skip build and test on a pull request that touches no build path (kanban, docs, ...).

Tracked by timewarp-ganda 656 (architecture reposet rollout).

Survey 2026-11-16 for this repo: no `pull_request` paths filter; `dev workflow` does not classify. Work: add the classifier call.

## Goal (implementer restatement)

Every pull request in timewarp-ramani must report a `CI` check, and a pull request that touches only
non-build paths (kanban, docs, ...) must skip build and test quickly instead of running the full pipeline.
The skip decision comes from the shared `PullRequestBuildClassifier` in `TimeWarp.Nuru.DevCli` 4.0.0-beta.15,
not from a local rule or a workflow `paths` filter.

Acceptance:
- `ganda repo audit --fix` run first; anything it changes is committed.
- `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` pinned at 4.0.0-beta.15.
- `dev workflow` (PR/merge path) calls `PullRequestBuildClassifier.DecideAsync` before any build step; on a
  skip it prints the classifier message and exits 0. Release path unchanged.
- `workflow.yml` `pull_request` trigger has no `paths`/`paths-ignore`; the `push` filter stays with a why comment.
- Every input outside the default build roots that feeds the build is declared through
  `pullRequestBuild.buildPaths` in `.timewarp/dev.jsonc`: the packed root `readme.md`, `assets/logo.png`, and
  `third-party-notices.md` (packed into TimeWarp.Ramani.Pele and TimeWarp.Ramani.Blazor; round 1 M1).
- No local copy of the classification rule in `tools/dev-cli/`.
- `ganda repo audit` clean (including the ganda 655 CI-standard checks); build and test pass.

## Requirements

1. Run `ganda repo audit --fix` first and commit what it changes.
2. Bump the `TimeWarp.Nuru.DevCli` pin to `4.0.0-beta.15` (and `TimeWarp.Nuru` to the same version if pinned).
3. In the `workflow` command's pull-request path, call `PullRequestBuildClassifier.DecideAsync` first. On skip,
   print its message and exit 0. Push and release paths are unchanged.
4. Remove `paths` / `paths-ignore` from the `pull_request` trigger of `.github/workflows/workflow.yml`. Keep any
   `push` filter and add a comment saying why (a kanban-only merge must not rebuild and upload packages).
5. If this repo builds from roots outside the classifier defaults (`source`, `tests`, `tools`, `msbuild`), declare
   them through the classifier's config (`PullRequestBuildConfig`), not by copying or editing the rule.
6. No local copy of the classification rule remains in `tools/dev-cli/`.
7. `ganda repo audit` passes, including both CI-standard checks from ganda 655.

## Checklist

- [x] `ganda repo audit --fix` run and committed (it changed nothing)
- [x] DevCli pin at 4.0.0-beta.15
- [x] `dev workflow` calls the shared classifier on pull requests; skip exits 0 with its message
- [x] No `paths` filter on `pull_request`; `push` filter kept with a why comment
- [x] Extra build roots (if any) declared through config
- [x] `ganda repo audit` clean
- [ ] This task's pull request shows a `CI` run (record the URL in Results)

## Results

### Changes

- `Directory.Packages.props`: `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` 4.0.0-beta.14 -> 4.0.0-beta.15.
- `tools/dev-cli/endpoints/workflow-command.cs`: the PR/merge path (`RunPrAsync`) finds the repo root, then calls
  `PullRequestBuildClassifier.DecideAsync(RepoRoot, Ct)` before self-install. It prints the decision message; on a
  skip it prints `Pipeline SUCCEEDED (build and test skipped)` and returns with exit code 0. Push/merge and local
  runs always build (the classifier answers build for any non-`pull_request` event). Release path unchanged.
  Design region updated.
- `.timewarp/dev.jsonc`: `pullRequestBuild.buildPaths = ["readme.md", "third-party-notices.md", "assets/**"]`.
  Every package packs the root `readme.md` and `assets/logo.png`, and TimeWarp.Ramani.Pele and TimeWarp.Ramani.Blazor
  pack the root `third-party-notices.md` (round 1 M1). The default rule would treat those as non-build. Inventory
  (grep of `$(RepositoryRoot)` items in every `*.csproj` / `*.props` / `*.targets`): no other packed or compiled
  input lives outside the protected roots: `samples/` non-markdown files already build under the default rule, and
  `Directory.*.props`, `global.json`, `nuget.config`, `BannedSymbols.txt` are not markdown, so they build.
- `.github/workflows/workflow.yml`: the `pull_request` trigger already had no `paths` filter (kept, comment now
  names the classifier). The `push` paths filter is kept; its comment says a kanban-only merge must not rebuild and
  upload packages. `Upload Artifacts` uses `if-no-files-found: ignore` on `pull_request` (a skipped PR packs
  nothing) and stays `error` on push.
- No local copy of the classification rule exists in `tools/dev-cli/` (the rule ships as DevCli content).
- `ganda repo audit --fix` (run first) changed no files; the only failure before the work was
  `dev-workflow-classifier`, now PASS.

### Gates

| Gate | Command | Result |
|------|---------|--------|
| Build | `./bin/dev build` (fix pass round 1, after the M1 `dev.jsonc` edit) | PASS, 0 errors (3 pre-existing warnings: RS1041 x2, CM004 test fixture) |
| Test | `./bin/dev test` (fix pass round 1) | PASS, 777 total, 0 failed |
| Audit | `ganda repo audit` (fix pass round 1, after the last edit) | PASS, "Repository passes all audit checks." (`dev-workflow-classifier` PASS) |

### How to validate

Smoke (simulated kanban-only pull request; HEAD~1..HEAD on the task branch before this commit was the kanban
move commit, use any base/head pair whose diff is only `kanban/**`):

```bash
B=<base sha>; H=<head sha>   # git diff --name-only $B...$H lists only kanban/ paths
echo "{\"pull_request\":{\"base\":{\"sha\":\"$B\"},\"head\":{\"sha\":\"$H\"}}}" > /tmp/event.json
GITHUB_EVENT_NAME=pull_request GITHUB_EVENT_PATH=/tmp/event.json ./bin/dev workflow; echo "exit=$?"
```

Expect: `Pull request changes only declared non-build paths. Skipping build and test. The rule is
PullRequestBuildClassifier (TimeWarp.Nuru.DevCli). (1 changed paths)`, then `Pipeline SUCCEEDED (build and test
skipped)`, and `exit=0`. Run 2026-11-17 with base 5ec96a1 / head 2ff7d3d: matched exactly.

Expect also: `ganda repo audit` shows `dev-workflow-classifier` PASS. This task's pull request shows a `CI` run
that executes the full pipeline (it changes `tools/`, `.github/workflows/`, and `Directory.Packages.props`).

Smoke (round 1 M1, a pull request that changes only `third-party-notices.md`): build a commit object off HEAD that
edits only that file, without moving the branch, and run the workflow against it:

```bash
B=$(git rev-parse HEAD); export GIT_INDEX_FILE=$(mktemp -u /tmp/idx.XXXX); git read-tree HEAD
BLOB=$( (git show HEAD:third-party-notices.md; echo smoke) | git hash-object -w --stdin)
git update-index --cacheinfo 100644,$BLOB,third-party-notices.md; T=$(git write-tree); unset GIT_INDEX_FILE
H=$(git commit-tree $T -p $B -m smoke)
echo "{\"pull_request\":{\"base\":{\"sha\":\"$B\"},\"head\":{\"sha\":\"$H\"}}}" > /tmp/event.json
GITHUB_EVENT_NAME=pull_request GITHUB_EVENT_PATH=/tmp/event.json ./bin/dev workflow 2>&1 | head -5
```

Expect: `Build path changed: third-party-notices.md. Full build.` (the pipeline then proceeds to self-install and
build; `head -5` stops it). Run 2026-11-17 fix pass: matched. The kanban-only smoke above was rerun in the same
pass and still prints the skip message and exits 0.

### Follow-ups

- Checklist item "This task's pull request shows a `CI` run (record the URL in Results)" waits for the host
  open-pr node; the PR is not opened from this oracle.
- Pre-existing, out of scope: the `push` paths filter does not list `readme.md` or `assets/**`, so a merge that
  changes only the packed readme or logo does not re-pack on master. The release path promotes the CI artifact of
  the tagged commit, so such a change ships with the next code merge.

### Review

Two rounds, roster general. Round 1 effort 2; round 2 effort 1 (delta since `3a23f8b2`).
Final counts (round 2 ledger `review/round-2/merged.md`): bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0.
Disposition: clean (`review/disposition.md`). M1 (`third-party-notices.md` in `pullRequestBuild.buildPaths`) was fixed
in the round 1 fix pass and re-checked in round 2. No wontfix and no escalation.
Framework: `review/review-framework.md`. Round 1 ledger: `review/round-1/merged.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes


After merge, the ganda 656 tracker proves a kanban-only pull request here reports `CI` success and merges with
plain `ganda pr merge` (no `--allow-no-ci`).

## Session

- Created: 64677b22-d705-4b25-b537-4b53732bcb92 (2026-11-16)
- 2026-11-17 implement oracle (claude): classifier wired, DevCli beta.15, build/test/audit green.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9a3ca8b5-8cc0-4d9a-89e3-47598d327106, max-turns 500, Done — 2026-11-16T17:14:48Z
- Review oracle: grok, session 01a1e55a-d209-7ee3-820f-69574c7b3ea5, effort 2, roster general, round 1, 2026-11-17. M1 open. Disposition not written.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e55a-d209-7ee3-820f-69574c7b3ea5, max-turns 120, artifacts general.md, merged.md — 2026-11-16T17:22:03Z

- 2026-11-17 implement-fix oracle (claude), review round 1 fix pass: M1 fixed (`third-party-notices.md` in
  `pullRequestBuild.buildPaths`); build, test, audit rerun.
- Review oracle: grok, session 01a1e563-c12f-7873-becd-d1d215b51cb8, effort 1, roster general, round 2, 2026-11-17. Disposition clean. No new findings.

## Learnings

- Misread: `## Goal (implementer restatement)` treats the out-of-default inputs that feed the build as the packed root `readme.md` and `assets/logo.png` only. Requirement 5 asks for every input outside the classifier defaults (`source`, `tests`, `tools`, `msbuild`) that feeds the build to be declared through `PullRequestBuildConfig`. `third-party-notices.md` is packed into TimeWarp.Ramani.Pele and TimeWarp.Ramani.Blazor and was left undeclared. Round 1 M1.
