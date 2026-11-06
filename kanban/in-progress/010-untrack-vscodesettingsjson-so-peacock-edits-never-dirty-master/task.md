# Untrack .vscode/settings.json so Peacock edits never dirty master

## Description

The Peacock VS Code extension rewrites `.vscode/settings.json` on every window
open. While that file is tracked, master is dirty whenever the editor has been
opened, and `ganda kanban claim` refuses to fast-forward, blocking every task
launch. Same fix taratibu applied in its task 065.

## Goal (implementer restatement)

Stop git from tracking `.vscode/settings.json`, so Peacock's per-window rewrites
never leave master dirty and never block `ganda kanban claim` from fast-forwarding.

Acceptance criteria:

- `.gitignore` no longer whitelists `.vscode/settings.json`. `tasks.json`, `launch.json`,
  `extensions.json`, and `*.code-snippets` stay whitelisted and tracked.
- The index no longer has `.vscode/settings.json` (`git rm --cached`). The working copy stays on disk.
- `ganda repo audit` passes. The `vscode-window-icon` check still passes against the local, untracked file.

## Checklist

- [x] `.gitignore`: stop whitelisting `.vscode/settings.json` (other .vscode files stay tracked)
- [x] `git rm --cached .vscode/settings.json`; the local copy stays on disk
- [x] Audit still passes; audit and tooling can still write the file locally

## Session

- Implement oracle (2026-11-07): verified the committed change, ran the audit (pass), wrote Results
- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), Steve asked after 008 claim was blocked
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1b605796-bb0d-4afe-9b41-860ac4d16acf, max-turns 500, Done — 2026-11-06T17:45:35Z
- Review oracle: grok session 01a1b1f7-b5d0-7873-8b0e-d579f7d76a2c (2026-11-07), effort 1, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b1f7-b5d0-7873-8b0e-d579f7d76a2c, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-06T17:50:38Z

## Results

- `.gitignore` drops `!.vscode/settings.json` and gets a comment that explains why (task 010, taratibu 065).
- `.vscode/settings.json` is out of the index (commit d62a376). The local copy stays on disk.
- `git check-ignore -v .vscode/settings.json` matches `.gitignore:407:.vscode/*`. `.vscode/tasks.json` is still tracked.
- `ganda repo audit`: 38 passed, 0 failed, 1 skipped (`runfile-project`, no directives). `vscode-window-icon` passes.
- No product code changed, so no build or test run was needed.

### How to validate

Smoke:

```bash
git ls-files .vscode
git check-ignore -v .vscode/settings.json
echo '// peacock' >> .vscode/settings.json && git status --short; git checkout -- . 2>/dev/null; ganda repo audit
```

Expect: `git ls-files` lists only `.vscode/tasks.json`. `check-ignore` reports `.gitignore:407:.vscode/*`.
After you edit `settings.json`, `git status --short` prints nothing (the tree stays clean). The audit exits 0.
Then undo the test edit to `settings.json` by hand.

### Review

- Round 1, effort 1, roster: general
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. Final open count: 0
- Disposition: clean (`review/disposition.md`). No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`
- The goal restatement matches the original task. No misread.

## Review

- Round 1: Done
