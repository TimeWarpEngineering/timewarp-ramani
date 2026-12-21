# Work: 053 Move TimeWarp tool config and Ganda audit baselines to .tools/timewarp

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2.
- Follow its Procedure in the claimed worktree: save the pinned procedure script (`tools-timewarp-path-migration.sh`) outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the edits its Allowed updates table permits, one commit, then post-checks Q1 to Q9 on it. Record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a `paths-ignore` filter that `ttp triggers` stops on, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked, naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write a `### Migration evidence` section: the plan lines, then one line per check id with its kind (ran, source review, host, after merge) and its result.
- Done when, on the merged default branch, `.timewarp/dev.jsonc`, `.timewarp/ganda.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json`, `.timewarp/source-comments-baseline.json` and `.timewarp/region-annotations-baseline.json` are all missing.
- Recheck first: test those conditions again in the claimed worktree before changing anything.

## Results

Moves this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to their ADR-0015 canonical paths under `.tools/timewarp/`, following the TimeWarp tooling path migration specification revision 2 (repo change spec tools-timewarp-paths). Four tracked files move with unchanged bytes and mode: `dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `ganda.jsonc`, `suppression-baseline.json` and `line-cap-baseline.json` to `.tools/timewarp/ganda/` (baselines under `audit/`). No key, value or baseline entry changes. The two references that named the legacy `dev.jsonc` path (a line in `documentation/developer/guides/releasing.md` and the Design-region comment in `tools/dev-cli/endpoints/workflow-command.cs`) now name the canonical path. Git hooks, `.gitignore` (`/.timewarp/signals/`), workflow filters and versions are unchanged; no package bump, no release.

### Migration evidence

Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161 (page blob cfcfe8af0b830cce7e33a44af5bdc19ac3c87198, procedure blob 0e503cd45e4fc1e161820052f57c73676cb2a9af)
Plan:
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: legacy-only => move
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: legacy-only => move
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: legacy-only => move
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: missing => none
Apply: `ttp apply` exit 0, `result: moved 4, removed 0 identical legacy copies`.
Checks:
- Recheck ran: `.timewarp/dev.jsonc`, `ganda.jsonc`, `suppression-baseline.json`, `line-cap-baseline.json` tracked at origin/HEAD d2d7345, so the change was still needed.
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; `merge-base --is-ancestor 23859d8d 22ec1a3c` exit 0
- P2 ran: Directory.Packages.props:31 pins TimeWarp.Nuru.DevCli 4.0.0-beta.26
- P3 ran: origin/HEAD d2d7345 tracks .timewarp/dev.jsonc 100644 962d8973, .timewarp/ganda.jsonc 100644 947cfc84, .timewarp/line-cap-baseline.json 100644 be32275d, .timewarp/suppression-baseline.json 100644 b0863f4f; nothing under .tools
- P4 ran: `Config file:` .timewarp/ganda.jsonc from the root and from source/ (legacy-only state selects the legacy copy); strategy not set (git-tag), packages not set; no conflict warning
- P5 ran: probes from the root and source/: readme.md (buildPaths) pull_request `Build path changed: readme.md` decision: build; kanban-only pull_request decision: skip; kanban-only push decision: build; no conflict warning, no `could not be read`
- P6 ran: `ganda repo audit --verbose` passes (43 passed, 0 failed, 2 advisory warnings: glossary-stale, vscode-window-icon); analyzer-suppressions 76, none above the baseline; source-file-line-cap PASS; source-comments SKIP (off in [ganda.audit]); region-annotations PASS
- P7 ran: `ttp refs` 2 matches: documentation/developer/guides/releasing.md:32, tools/dev-cli/endpoints/workflow-command.cs:9 (a wider `git grep` for `.timewarp` and the baseline names found no other reader outside kanban/ and .gitignore)
- P8 ran: `ttp triggers` exit 0; workflow.yml pull_request runs for every legacy path (no-filter); workflow.yml push skips every legacy path (paths filter lists no .timewarp/ entry), so no `=> needs .tools/**` line
- P9 source review: releasing.md:32 prose (replace); workflow-command.cs:9 Design-region code comment (replace); no stopping match, no paths-ignore; ganda.jsonc declares no `worktree.onCreate`; dev.jsonc buildPaths name neither namespace
- Q1 ran: `ttp check` check: pass (four canonical files keep mode 100644 and their origin/HEAD blobs)
- Q2 ran: `git diff -M --stat origin/HEAD...HEAD`: four renames at 100%, releasing.md and workflow-command.cs one line each; the other entries are this task's kanban task.md and work.md
- Q3 ran: `Config file:` .tools/timewarp/ganda/ganda.jsonc from the root and source/; strategy and packages as P4
- Q4 ran: same probes as P5 from the migration commit 73972f4, root and source/: readme.md build, kanban-only pull_request skip, kanban-only push build; no conflict warning
- Q5 ran: Q3 and Q4 in the claimed linked worktree from the root and source/; Q3 in a `git clone --no-local` scratch clone of the branch: `Config file:` /tmp/ttp053-clone/.tools/timewarp/ganda/ganda.jsonc from the root and source/; clone removed
- Q6 ran: `ganda repo audit --verbose` passes (44 passed, 0 failed, same 2 warnings; dev-audit now runs because tools/ changed and passes); analyzer-suppressions 76, source-file-line-cap PASS, source-comments SKIP, region-annotations PASS, equal to P6. Suppression probe (`#pragma warning disable CA1822` appended to workflow-command.cs): analyzer-suppressions FAIL naming .tools/timewarp/ganda/audit/suppression-baseline.json; reverted, `git status` clean. Line-cap probe n/a: the moved line-cap baseline lists no file (`{"files": {}}`), so it is checked by result only (P6 equals Q6).
- Q7 ran: base 86a2c33 to a commit holding only the `ttp apply` result: pull_request `Build path changed: .timewarp/dev.jsonc` decision: build; push decision: build. Migration commit to a probe changing only .tools/timewarp/ganda/audit/line-cap-baseline.json: pull_request `Build path changed: .tools/timewarp/ganda/audit/line-cap-baseline.json` decision: build
- Q8 ran: `ttp triggers` exit 0; workflow.yml pull_request runs for every canonical path; push decisions for the legacy paths equal P8 (skips)
- Q9 n/a: ganda.jsonc declares no `worktree.onCreate`
- Q10 host: see the walk's audit and attest step and the pull request checks
- Q11 after merge: Flow 273. Note: workflow.yml `on.push` has a paths filter without `.timewarp/` or `.tools/`, so the merge commit's push run starts because the merge also changes `tools/**` (workflow-command.cs), not because of the moved files.

### How to validate

Gates on this tree:
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` (tools/dev-cli/ changed): pass
- `./bin/dev build`: pass, 0 errors (294 pre-existing TW0007 warnings in samples/ramani-blazor-demo)
- Test files: none added or edited. The production edit is a comment in tools/dev-cli/endpoints/workflow-command.cs; no test file references WorkflowCommand, so no test file covers it.
- `ganda repo audit --fix`: pass (45 passed, 0 failed, 1 advisory warning: glossary-stale); it changed no tracked file

Smoke:
- `git ls-files .timewarp .tools` lists only `.tools/timewarp/dev-cli/dev.jsonc`, `.tools/timewarp/ganda/ganda.jsonc`, `.tools/timewarp/ganda/audit/suppression-baseline.json` and `.tools/timewarp/ganda/audit/line-cap-baseline.json`.
- `ganda config repo check-version` prints `Config file: .../.tools/timewarp/ganda/ganda.jsonc`.
- `git diff -M --summary origin/master...HEAD` shows the four files as renames at 100%.

Expect: no file under `.timewarp/` is tracked, the audit passes with 76 analyzer suppressions, and the pull request CI builds.

### Review

Round 1 (general, effort 1) at `3c7460f6fceeb47ae434ecb4f7228b531f9d0cd9` was clean. No bugs, suggestions or nits were raised. Open, fixed and wontfix counts are all zero. The four moves preserve blobs and modes, and the two path edits follow revision 2. The recorded probes cover config discovery, audit behavior and workflow classification. Q10 belongs to the host and Q11 follows merge.

See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c2072de7-4da9-4f8b-ac53-e458f5d426ee, max-turns 500, Done — 2026-12-21T09:17:26Z
- Review round 1 on 2026-12-21 by Codex (general, effort 1), with read-only reference search by /root/references.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json — 2026-12-21T09:19:01Z

## Review

- Round 1: Done
