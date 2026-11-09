# Round 2 — general
**Date:** 2026-11-09
**Scope reviewed:** fix delta `eab07f0..6832834`, product paths only (`readme.md`, one line)

## Summary

The fix pass changed one readme line. The demo publish command is now `dotnet publish samples/ramani-blazor-demo -c Release`, with the project as a positional argument, and the line names the output folder `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`. I ran that command in this worktree. It published with no warnings, the linker ran, and the named `wwwroot` folder exists. The project targets `net10.0` and does not override the output path, so the named path is correct. No other doc still uses the broken `dotnet publish --project` form. The `dotnet run --project` comment in `tools/dev-cli/endpoints/run-command.cs` is valid, because `dotnet run` does accept `--project`.

## Prior findings

- M1 (bug, `readme.md:29`): fixed. Verified with the command above.

## Issues

None.
