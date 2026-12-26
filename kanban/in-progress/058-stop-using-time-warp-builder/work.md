## Goal (implementer restatement)

- Stop using TimeWarp.Builder
`TimeWarp.Builder` holds two small interfaces, `IBuilder<T>` and `INestedBuilder<T>`. The builders here implement them, and nothing takes a builder as one of these interfaces. The package is being retired, so remove the interfaces from the builders and drop the dependency.
- Search again for code that uses `IBuilder<>` or `INestedBuilder<>` as a type: a parameter, a field, a constraint, a cast or a pattern. If there is one, stop and write it in `work.md` before going on.
- Remove the interfaces from the builder declarations. Keep every `Build()` and `Done()` method and what it returns.
- Remove the package reference, its version, the global `using` and every sentence that names the package.
- Correct the publish check, which expects at least one dependency. Some packages may have none afterwards.
- Build and run the tests and the samples.
- Add no replacement interface of our own.
- Do not cut a release here.

## Session

2026-12-27, task 058 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:33:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 625e9131-8e7a-4b21-ac32-a1d54a9394ed, max-turns 80, artifacts verdict.json — 2026-12-26T18:36:08Z

## Review

- Round 1: Done

## Notes

The interface search found ten builder declarations and two generator test helpers that use typeof to locate the assembly. No parameter, field, constraint, cast or pattern consumes either interface. The helpers can drop that metadata reference with the dependency.

## Results

Removed the retired TimeWarp.Builder dependency from five Ramani projects and the two generator test drivers. Ten concrete builders retain their fluent methods and return values. Code that treated a builder as either retired interface must now use the concrete type. The package check accepts packages with no dependencies, still checks every declared dependency against the public list, and still forbids dependencies in the source-only package.

### How to validate

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install` followed by `./bin/dev build`. Expect a Release build. Both passed with 294 build warnings and zero errors.
- `./bin/dev --capabilities` lists no test file parameter. Neither driver has a standalone Jaribu guard. CI runs them as part of their projects. Locally, after `npm ci --prefix tests/mermaid-parse`, run `RAMANI_REQUIRE_MERMAID=1 tests/$name/bin/Release/net11.0/$name` sequentially for the names below. Expect no failures or skips.
- `tests/timewarp-ramani-tests/generator/ramani-generator-driver.cs` covered by `timewarp-ramani-tests`, 575 passed.
- `tests/timewarp-ramani-classes-tests/generator/class-model-generator-driver.cs` covered by `timewarp-ramani-classes-tests`, 219 passed.
- `timewarp-ramani-interactions-tests` passed 35, `timewarp-ramani-packages-tests` passed 47 and `timewarp-ramani-usecases-tests` passed 45.
- `samples/ramani-aot-host/bin/Release/net11.0/ramani-aot-host` passed the trace and door checks in the managed Release build.
- `dotnet run --project samples/ramani-blazor-demo -c Release --no-build --no-launch-profile --urls http://127.0.0.1:15858` served the demo. Playwright confirmed diagram titles and SVG text on /, /classes, /objects, /sequences, /packages and /use-cases. The favicon request returned 404.
- `./bin/dev pack` verified all 15 local packages. Inspect the nuspec files and expect no dependency on the retired package. All 15 passed.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings about build code style, pull request OIDC permissions and one unmatched written path.

### Review disposition

- Round 1, effort 1, roster `general` (reviewer-claude, claude-opus-5-6). Counts: bug 0, suggestion 0, nit 0. Disposition: clean. Files: `review/review-framework.md` and `review/round-1/`.
- The recorded build, tests and pack ran before `ganda repo audit --fix` raised the version to 1.0.0-beta.37 and bumped Amuru, Build.Tasks, Jaribu and Nuru. The packed files are 1.0.0-beta.36. The pele, roslyn, taratibu and devtools test projects were built but have no recorded run. CI on the pull request covers both.
- Follow-up when timewarp-architecture takes the next Ramani version: `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs:59` and `:67` expect `TimeWarp.Builder.dll` in the runtime assets, which may no longer arrive through Ramani.
