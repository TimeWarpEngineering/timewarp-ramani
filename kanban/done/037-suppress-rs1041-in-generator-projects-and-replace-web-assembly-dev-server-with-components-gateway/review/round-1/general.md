# Round 1 — general
**Date:** 2026-11-28
**Scope reviewed:** branch `task/037-suppress-rs1041-in-generator-projects-and-replace` vs `master` (commit 715446c plus kanban moves), against `## Goal (implementer restatement)`, the original task, and the kitchen `## Results` / `### How to validate` record.

## Summary

The change does what the task asks. Both generator projects suppress only RS1041 in a second `NoWarn` next to the existing one, with the task 028 comment worded as the task prescribes. The suppression baseline records those two entries so the `analyzer-suppressions` ratchet matches the disk. This is the deliberate, documented suppression the task asks for, not a silenced check. Gateway 11.0.0 replaces DevServer in `Directory.Packages.props` and the demo csproj, still with `PrivateAssets="all"`. The launch profile binds `https://0.0.0.0:5297;http://0.0.0.0:5296` with `launchBrowser` false. `dev run` checks the dev certificate, creates it when it is missing, prints the remedy line, and prints the reachable HTTPS URLs. The readme and the Design regions describe the new behavior. No stale DevServer or `5295` reference is left anywhere outside kanban (checked with `rg --hidden`). The restatement matches the task, so there is no misread.

The one addition beyond the brief is `StaticWebAssetSpaFallbackEnabled`. The csproj comment explains it, and the record has `curl -k` 200 for `/classes` behind it. Overall risk is low.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/037-…/task.md (Checklist "Build, run, test, audit clean of both warnings"; Results "Gates")
- Description: Task step 5 asks for `./bin/dev test`, and the checklist item is ticked. The Results say the test gate was not run locally ("CI runs `./bin/dev test`"). The record is honest, but the ticked checklist reads as more than was done. The diff does not touch `tests/`, and no test project references the demo or the dev CLI, so the risk is low.
- Suggestion: Rely on CI. The host merge waits for CI's `./bin/dev test` and refuses red.
- Status: open
