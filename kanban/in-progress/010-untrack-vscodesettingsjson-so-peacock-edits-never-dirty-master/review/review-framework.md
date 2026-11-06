# Review framework — task 010

**Date:** 2026-11-07
**Host task:** kanban/in-progress/010-untrack-vscodesettingsjson-so-peacock-edits-never-dirty-master/
**Diff scope:** branch `task/010-untrack-vscodesettingsjson-so-peacock-edits-never` vs `master` — `.gitignore`, removal of tracked `.vscode/settings.json`, task kitchen `task.md`
**Plan / brief:** Stop tracking `.vscode/settings.json` so Peacock rewrites do not dirty master or block `ganda kanban claim`. Drop the `!.vscode/settings.json` whitelist, `git rm --cached` the file, keep the working copy, and keep `ganda repo audit` (including `vscode-window-icon`) passing against the local file.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer-claude `1b605796-bb0d-4afe-9b41-860ac4d16acf`; review oracle grok `01a1b1f7-b5d0-7873-8b0e-d579f7d76a2c`

## Budget (by-diff)

- Lines changed: 62
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
