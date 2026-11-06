# Round 1 — general
**Date:** 2026-11-07
**Scope reviewed:** branch `task/010-untrack-vscodesettingsjson-so-peacock-edits-never` vs `master` — `.gitignore`, removal of tracked `.vscode/settings.json`, and the task kitchen. Effort 1, general only.

## Summary

The change stops git from tracking `.vscode/settings.json` and leaves the working copy on disk. `.gitignore` removes the `!.vscode/settings.json` re-include (replaced by a comment at line 408) and keeps the whitelists for `tasks.json`, `launch.json`, `extensions.json`, and `*.code-snippets`. `git ls-files .vscode` lists only `.vscode/tasks.json`. `git check-ignore -v --non-matching` shows `.vscode/settings.json` covered by `.gitignore:407:.vscode/*`, and the other four paths still match their `!` lines. The on-disk file still sets `window.title` (includes `timewarp-ramani`), `timewarp.blurImagePath`, `peacock.color`, and `peacock.remoteColor`.

`ganda repo audit` in this worktree: 38 passed, 0 failed, 1 skipped (`runfile-project`). `vscode-window-icon` passed. The goal restatement matches the original task: drop the whitelist exception and untrack the file, the same fix taratibu task 065 applied. No product defect found.

The Results smoke appends a text line to the ignored settings file. The window-icon check searches for key strings, so that suffix does not fail the check, and Results already say to undo the edit by hand. That is not a finding.

## Issues

None.
