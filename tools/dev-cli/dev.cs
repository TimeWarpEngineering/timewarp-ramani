#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the dev CLI
#endregion
#region Design
// Thin wrapper around TimeWarp.Nuru. Shared endpoints (clean, self-install,
// check-version, release) come from TimeWarp.Nuru.DevCli and require the DI
// registrations below (NURU050 names any that are missing).
//
// UseTelemetry is on so a CI job or a ganda walk that shells out to dev exports one command span per
// route. The OTLP endpoint stays unset here: an unset OTEL_EXPORTER_OTLP_ENDPOINT exports nothing.
// ServiceName is the literal timewarp-ramani-dev; OTEL_SERVICE_NAME overrides it (ganda repo audit
// dev-cli-telemetry, task 034).
//
// ═══════════════════════════════════════════════════════════════════════════════
// DEV CLI - timewarp-ramani DEVELOPMENT TOOL
// ═══════════════════════════════════════════════════════════════════════════════
//
// Usage:
//   As runfile:  dotnet run tools/dev-cli/dev.cs -- <command>
// As AOT:      ./bin/dev <command>
//
// Run `./bin/dev --help` for available commands.
//
// To bootstrap:
//   dotnet run tools/dev-cli/dev.cs -- self-install
//   direnv allow
//   dev --help
// ═══════════════════════════════════════════════════════════════════════════════
//
// TimeWarp.Pele and TimeWarp.Taratibu restore from the private github-timewarp source (nuget.config).
// When NuGetPackageSourceCredentials_github-timewarp is unset, fill it from `gh auth token`.
// Nested dotnet processes inherit it. The token is never printed.
#endregion

await GitHubPackagesRestore.PrepareAsync();

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-ramani")
  .UseTelemetry(options => options.ServiceName = "timewarp-ramani-dev")
  .ConfigureServices(services =>
  {
    services.AddSingleton<IRepoCleanService, RepoCleanService>();
    services.AddSingleton<NuGetVersionService>();
    services.AddSingleton<IRepoConfigService, RepoConfigService>();
    services.AddSingleton<IPackableProjectService, PackableProjectService>();
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args);
