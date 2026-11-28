# Suppress RS1041 in generator projects and replace WebAssembly.DevServer with Components.Gateway

## Description

`dev run` on master (2026-11-28) prints two kinds of build noise:

1. **RS1041** on `source/timewarp-ramani-generators` and `source/timewarp-ramani-classes-generators`: "This compiler extension should not be implemented in an assembly with target framework '.NET 11.0'." Task 028 moved both generators from netstandard2.0 to net11.0 on purpose (Steve: Visual Studio loading is not a goal; every other TimeWarp generator targets net11.0). RS1041 is the Roslyn analyzers' opinion that generators must target netstandard2.0; it is noise here. timewarp-source-generators made the same choice and suppresses only RS1041 in its csproj with a comment naming the decision.
2. **Microsoft.AspNetCore.Components.WebAssembly.DevServer is deprecated** in .NET 11; the runtime warning says to use `Microsoft.AspNetCore.Components.Gateway` instead. The demo (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj` line 23, `Directory.Packages.props` line 39) still references DevServer 11.0.0.

3. **The demo is unreachable from the Windows browser.** `launchSettings.json` binds `http://127.0.0.1:5295`. This machine runs WSL2 with `networkingMode=bridged` (`/etc/wsl.conf`), so WSL has its own IP and there is no localhost forwarding to Windows; a loopback-only bind is refused from the host (ERR_CONNECTION_REFUSED, seen 2026-11-28). `curl` inside WSL returns 200.

## Steps

1. In both generator csproj files add, next to the existing `NoWarn`, with a comment in the style of timewarp-source-generators (`source/timewarp-source-generators/timewarp-source-generators.csproj` lines 10-13):
   ```xml
   <!-- RS1041 says a compiler extension should target netstandard2.0. Targeting net11.0 is the
        decision (task 028): the package needs the .NET 11 SDK compiler and does not load in
        Visual Studio. Only RS1041 is suppressed. -->
   <NoWarn>$(NoWarn);RS1041</NoWarn>
   ```
   Suppress nothing else.
2. Replace `Microsoft.AspNetCore.Components.WebAssembly.DevServer` with `Microsoft.AspNetCore.Components.Gateway` 11.0.0 in `Directory.Packages.props` and the demo csproj (keep `PrivateAssets="all"`). Check `samples/ramani-blazor-demo/Properties/launchSettings.json` and the `dev run` command in `tools/dev-cli` still start the app; adjust if Gateway changes the launch profile shape.
3. `./bin/dev build` must show no RS1041 and `./bin/dev run` no DevServer deprecation warning. Load the demo once and confirm the state, class, use case, and (if task 020 has landed) sequence pages render.
4. Bind the demo on all interfaces: `applicationUrl` to `http://0.0.0.0:5295` in `samples/ramani-blazor-demo/Properties/launchSettings.json` (and any `--urls` the `dev run` command passes). Make `dev run` print the reachable URLs: the WSL address from `hostname -I` plus `localhost`, so the operator can click one from Windows. Keep `launchBrowser` false.
   Binding alone is not enough. Blazor WebAssembly requires `crypto.subtle`, available only in a secure context (https or `localhost`). Opening `http://172.16.67.13:5296` from Windows reached the server but the runtime failed: "MONO_WASM: Assert failed: This engine doesn't support crypto.subtle" (2026-11-28). Pick one and document it in the demo readme:
   - serve https in `dev run` (`dotnet dev-certs https --export-path` so Windows can trust the certificate; print the https URL), or
   - a Windows-side port proxy so `http://localhost:5295` reaches WSL (`netsh interface portproxy add v4tov4 listenport=5295 connectaddress=<wsl ip> connectport=5295`), printed by `dev run` as the command the operator runs once.
   Interim workaround: Edge flag `edge://flags/#unsafely-treat-insecure-origin-as-secure` with the WSL origin.
5. `./bin/dev test`, `ganda repo audit`.

## Checklist

- [ ] RS1041 suppressed in both generator csproj files with the why-comment; no other code suppressed
- [ ] DevServer replaced by Components.Gateway; demo starts via `dev run`
- [ ] Build, run, test, audit clean of both warnings
- [ ] Demo reachable from the Windows browser via the WSL IP; `dev run` prints the URLs
- [ ] No version bump (beta.26 is unreleased; this ships in it or the next)

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-28)
