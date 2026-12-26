## Session

Implementer pass for task 061 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:53:41Z
- Review oracle: round 1, effort 1, roster general (grok), turn cap 80. No findings. Disposition clean. 2026-12-27.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2b459-2b5e-78d3-8d3d-79c4101539cb, max-turns 80, artifacts verdict.json — 2026-12-26T22:02:24Z

## Goal (implementer restatement)

Make `verify-samples` publish and run the AOT sample
- **RR-hosts-02:** `verify-samples` always reports success, and nothing publishes the AOT sample.
- **Change:** the command publishes `samples/ramani-aot-host`, runs it and returns its exit code. `dev workflow` then calls it. If that is too slow for pull requests, run it on `master` only.
- **Keep:** the command name, because `ganda repo audit` requires it.
- **Done when:** a broken sample makes the command fail.
- **Where:** `D/endpoints/verify-samples-command.cs:25-30`. The handler prints "Samples verified successfully!" and does nothing else.
- **Fix:** make the command publish the AOT host, run it, and return its exit code. Then call it from `dev workflow`. If AOT publish is too slow for every pull request, run it on `master` only.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Confirmed the success-only handler and missing workflow step before editing. The sample project already enables NativeAOT and treats warnings as errors. A local publish and run took 38 seconds, so verification runs on both PR and merge builds. Release promotion and the existing non-build classification stay unchanged.

## Results

`verify-samples` publishes the Ramani host in Release mode and runs the native executable. A failed publish stops verification immediately. The CLI propagates either failure code, so PR and merge builds stop before packing if the sample breaks.

### How to validate

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after switching to the typed Amuru publish builder.
- `./bin/dev build` passed with 283 warnings and zero errors.
- No test files reference `VerifySamplesCommand` or `WorkflowCommand`. The smoke checks exercise the installed CLI directly.
- Smoke with `./bin/dev verify-samples`. Expect exit 0 and PASS for seven traces, the SVG diagram and door outcomes and events. All passed on Linux x64. `file artifacts/ramani-aot-host/ramani-aot-host` confirmed a native ELF executable.
- Smoke with a temporary `dotnet` shim first on PATH that publishes an executable returning 37, then fails publish with 23 while the executable remains. Expect 37 then 23 and no run on the second call. Both passed. Removed the shim before the real publish.
- `ganda repo audit --fix` passed with 47 checks passed, zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Review disposition

- Outcome: clean after 1 round, effort 1, roster general. No findings were raised.
- The goal restatement matches the task. Verification stays on pull-request and merge builds because a local publish and run took 38 seconds.
- Records: `review/review-framework.md` and `review/round-1/merged.md`.
