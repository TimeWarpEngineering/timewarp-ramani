# Work — 052 Refresh outdated NuGet packages

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani (filter TimeWarp.Nuru*).
- TimeWarp.Nuru 4.0.0-beta.23 -> 4.0.0-beta.26 (dev-only: tools/dev-cli/Directory.Build.props).
- TimeWarp.Nuru.DevCli 4.0.0-beta.23 -> 4.0.0-beta.26 (dev-only: tools/dev-cli/Directory.Build.props).
- Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
- After the bump, build. Commit the bump.
- For each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never `ganda repo fix` an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.

