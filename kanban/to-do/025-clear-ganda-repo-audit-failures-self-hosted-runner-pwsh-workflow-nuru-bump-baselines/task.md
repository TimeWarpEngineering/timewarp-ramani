# Clear ganda repo audit failures (self-hosted runner, pwsh workflow, nuru bump, baselines)

## Description

`ganda repo audit` on master (ganda 1.0.0-beta.38, 2026-11-11) reported 8 failures, all from checks newer than the last walk that reported audit clean. Six are auto-fixable; two need hand edits.

## Results

`ganda repo audit --fix` applied, per policy:

- `.github/workflows/workflow.yml`: `runs-on` label `twe-001` replaced with `["self-hosted", "linux"]`; top-level `defaults.run.shell: pwsh` added; "Create job-local directories" rewritten in pwsh; "Prepare runner tools", "Check runner tools" and "Clean runner state" steps removed.
- `.github/scripts/self-hosted-runner.sh` deleted (retired; the linux runner image carries its tools).
- `.githooks/*.cs` memsearch hooks updated to the current form.
- `.gitignore`: `/.timewarp/signals/` added.
- `.timewarp/suppression-baseline.json` seeded.
- `Directory.Packages.props`: TimeWarp.Nuru and Nuru.DevCli 4.0.0-beta.11 → beta.12; TimeWarp.Amuru and Amuru.Tools 3.0.0-beta.1 → beta.2; TimeWarp.Terminal 1.0.2 → 2.0.0-beta.1.

By hand:

- Nuru 4.0.0-beta.12 pulls TimeWarp.Mediator 15, a breaking release: `ICommandHandler<,>` is gone and handlers return `ValueTask`. The six dev-cli handlers now implement `IRequestHandler<TCommand, Unit>` with `ValueTask<Unit> Handle`, `VerifySamplesCommand` returns `Unit.ValueTask`, and `WorkflowCommand.RunStepAsync` takes a `ValueTask<Unit>`. The first CI run on this branch caught it: the cached `bin/dev` binary had been built on beta.11, so the local build passed while the fresh `dotnet run --file tools/dev-cli/dev.cs` in CI failed.
- "Run CI Pipeline" step converted from bash to pwsh. Release and break-glass branches collapsed into one condition; `RAMANI_REQUIRE_MERMAID` set via `$env:`; `exit $LASTEXITCODE` propagates the dev-cli result.

Verification: fresh `dotnet run --file tools/dev-cli/dev.cs -- --help` compiles; `./bin/dev build` 0 errors, `./bin/dev test` all passed, `ganda repo audit` 44 passed, 1 warning (`ci-code-coverage`), 0 errors.

Not done: `ci-code-coverage` (Warning). It needs `Microsoft.Testing.Extensions.CodeCoverage` in each test project, the `--coverage` flags through the Amuru `DotNet.Test()` builder in `tools/dev-cli/endpoints/test-command.cs`, and an upload step. Separate task.

## Checklist

- [x] `ganda repo audit --fix` applied and committed
- [x] Workflow bash steps converted to pwsh
- [x] Build and tests pass on the bumped packages
- [x] Audit has no errors
- [ ] PR merged and master CI green on the self-hosted linux runner

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-11)

## Notes

Risk: the first CI run on this branch exercises the new runner label and the pwsh steps for the first time in this repo. If the job does not pick up a runner, the `["self-hosted", "linux"]` label set is the thing to check on the org runner.
