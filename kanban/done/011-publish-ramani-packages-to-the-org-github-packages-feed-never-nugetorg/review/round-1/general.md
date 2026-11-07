# Round 1 — general
**Date:** 2026-11-07
**Scope reviewed:** branch `task/011-publish-ramani-packages-to-the-org-github-packages` vs merge-base `47c5d6a`, product paths listed in `review/review-framework.md`.

## Summary

The change drops the NuGet.org OIDC scaffold from `workflow.yml` and ports taratibu's pack plus release-promote pipeline so push goes only to `https://nuget.pkg.github.com/TimeWarpEngineering/index.json` with `github.token`. `.timewarp/dev.jsonc` sets `checkVersionConfig.feeds` to `github-packages`, so `dev check-version` and `dev release` read that feed. Version stays `1.0.0-beta.20`. A local `./bin/dev check-version` on this worktree printed latest `1.0.0-beta.18` and "safe to release" for the six IsPackable package ids. No defects against the task or the restatement.

## Issues

<!-- None. Do not invent findings. -->
