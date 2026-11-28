# Suppress RS1041 in generator projects and replace WebAssembly.DevServer with Components.Gateway

## Description

`dev run` on master (2026-11-28) prints two kinds of build noise:

1. **RS1041** on `source/timewarp-ramani-generators` and `source/timewarp-ramani-classes-generators`: "This compiler extension should not be implemented in an assembly with target framework '.NET 11.0'." Task 028 moved both generators from netstandard2.0 to net11.0 on purpose (Steve: Visual Studio loading is not a goal; every other TimeWarp generator targets net11.0). RS1041 is the Roslyn analyzers' opinion that generators must target netstandard2.0; it is noise here. timewarp-source-generators made the same choice and suppresses only RS1041 in its csproj with a comment naming the decision.
2. **Microsoft.AspNetCore.Components.WebAssembly.DevServer is deprecated** in .NET 11; the runtime warning says to use `Microsoft.AspNetCore.Components.Gateway` instead. The demo (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj` line 23, `Directory.Packages.props` line 39) still references DevServer 11.0.0.

3. **The demo is unreachable from any other machine.** `launchSettings.json` binds `http://127.0.0.1:5295`. Steve views the demo from a laptop over WireGuard, so loopback never reaches it. Binding 0.0.0.0 alone is not enough either: Blazor WebAssembly needs `crypto.subtle`, which browsers expose only in a secure context (https or `localhost`). Verified 2026-11-28: `http://172.16.67.13:5296` reached the server but the runtime failed with "MONO_WASM: Assert failed: This engine doesn't support crypto.subtle"; `https://172.16.67.13:5297` with the ASP.NET dev certificate (after the browser's untrusted-cert warning) loaded every page. The architecture repo avoids all of this by serving https under `*.timewarp.work` hostnames with a trusted certificate.

## Steps

1. In both generator csproj files add, next to the existing `NoWarn`, with a comment in the style of timewarp-source-generators (`source/timewarp-source-generators/timewarp-source-generators.csproj` lines 10-13):
   ```xml
   <!-- RS1041 says a compiler extension should target netstandard2.0. Targeting net11.0 is the
        decision (task 028): the package needs the .NET 11 SDK compiler and does not load in
        Visual Studio. Only RS1041 is suppressed. -->
   <NoWarn>$(NoWarn);RS1041</NoWarn>
   ```
   Suppress nothing else.
2. Replace `Microsoft.AspNetCore.Components.WebAssembly.DevServer` with `Microsoft.AspNetCore.Components.Gateway` 11.0.0 in `Directory.Packages.props` and the demo csproj (keep `PrivateAssets="all"`). Check `launchSettings.json` and the `dev run` command still start the app; adjust if Gateway changes the launch profile shape.
3. `./bin/dev build` must show no RS1041 and `./bin/dev run` no DevServer deprecation warning.
4. Make `dev run` serve https on all interfaces: `applicationUrl` `https://0.0.0.0:5297;http://0.0.0.0:5296` in `launchSettings.json` (or the equivalent `--urls` from the `dev run` command), using the ASP.NET dev certificate (`dotnet dev-certs https` if missing; print the one-line remedy if Kestrel cannot find it). Print the reachable URLs: `https://<address>:5297` for each non-loopback IPv4 of the host plus `https://localhost:5297`. Keep `launchBrowser` false. Note in the demo readme that the dev certificate is untrusted on other machines and the browser warning is expected, and that http on a non-loopback address will not start Blazor WebAssembly.
5. `./bin/dev test`, `ganda repo audit`.

## Checklist

- [ ] RS1041 suppressed in both generator csproj files with the why-comment; no other code suppressed
- [ ] DevServer replaced by Components.Gateway; demo starts via `dev run`
- [ ] Build, run, test, audit clean of both warnings
- [ ] `dev run` serves https on 0.0.0.0 with the dev cert and prints reachable https URLs; demo loads from another machine
- [ ] No version bump (beta.26 is unreleased; this ships in it or the next)

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-28)
