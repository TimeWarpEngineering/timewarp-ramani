# Work — 054 Refresh outdated NuGet packages

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani (filter TimeWarp*).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.Builder 2.1.0-beta.2 -> 2.1.0-beta.3 (library).
- TimeWarp.Pele 1.0.0-beta.7 -> 1.0.0-beta.8 (library).
- TimeWarp.Taratibu 1.0.0-beta.26 -> 1.0.0-beta.28 (library).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only).
- TimeWarp.DevTools.Diagrams 1.0.0-beta.6 -> 1.0.0-beta.8 (library).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never name a text-deleting id such as TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set `<Version>` in source/Directory.Build.props from 1.0.0-beta.33 to 1.0.0-beta.34 (suffix -beta.N).
