# Untrack .vscode/settings.json so Peacock edits never dirty master

## Description

The Peacock VS Code extension rewrites `.vscode/settings.json` on every window
open. While that file is tracked, master is dirty whenever the editor has been
opened, and `ganda kanban claim` refuses to fast-forward, blocking every task
launch. Same fix taratibu applied in its task 065.

## Checklist

- [x] `.gitignore`: stop whitelisting `.vscode/settings.json` (other .vscode files stay tracked)
- [x] `git rm --cached .vscode/settings.json`; the local copy stays on disk
- [x] Audit still passes; audit and tooling can still write the file locally

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), Steve asked after 008 claim was blocked
