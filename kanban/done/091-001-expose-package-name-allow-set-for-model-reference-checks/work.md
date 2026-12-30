## Session

2026-12-30 · Implementer for 091-001
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T10:27:20Z
- Review oracle, round 1: general reviewer (Claude Code, model claude-opus-5-6), Done, 0 findings
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1458dc1d-224e-4c6c-883f-97f04c3f4c06, max-turns 80, artifacts verdict.json — 2026-12-30T10:28:29Z

## Goal (implementer restatement)

- Expose package-name allow-set for model reference checks
- Add a public wrapper, `PackageConformance.AllowsReference(PackageModelDefinition, string fromPackage, string toPackage)`, that uses that one allow-set. Do not copy the rule into a second loop, and do not grant `InternalsVisibleTo` to the model assembly.
- Add `AllowsReference` as a wrapper over the existing allow-set (own `Depends` / `Import` / `Merge`, inherited allow when the package declares no `Depends`, `IsolateChildren` / PK012 unchanged, not transitive through a supplier)
- Same package name returns true. Differing names return false when either package is absent. Null or empty names throw
- Tests cover a direct `Depends`, a missing edge, an inherited allow, a supplier that is not transitive, and an isolated boundary
- `PackageConformance.Check` and its observed-edge results stay as they are
- Out of scope: the model package, Roslyn, and DevTools. Those are 091-002, 091-003, and 091-004.
- `ganda kanban depend` lands a kitchen. The parent records ordering in the later children's `Depends on` lists. Leave `Lands-with: 091` in place.

## Results

`PackageConformance.AllowsReference` lets model callers check UML package names without binding them to observed names. It validates both names, allows equal names even when undeclared, and resolves distinct names before calling the existing `IsAllowed` rule. `Check` and its observed-edge diagnostics are unchanged.

### How to validate

- `./bin/dev build` passed with 0 errors and 18 warnings in existing files after removing an unnecessary test import.
- `tests/timewarp-ramani-packages-tests/conformance/allows-reference.cs` has no standalone Jaribu guard. CI runs it with the project. Locally, `tests/timewarp-ramani-packages-tests/bin/Release/net11.0/timewarp-ramani-packages-tests` passed all 53 tests including the five new cases and existing observed-edge checks.
- Smoke by calling `AllowsReference` on the unbound Features model in the isolation test.
- Expect Orders to inherit access to Domain and to be denied access to Billing across the isolated boundary.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 3 warnings (build-code-style, build-settings, gitignore-scope).

### Review disposition

- Round 1, effort 1, roster `general`, commit `6d1e77381ab768c884b424f233ef7e75ed47ab67`.
- Findings: 0 bug, 0 suggestion, 0 nit. Open: 0.
- Disposition: `clean`. The goal restatement matches the task.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.

## Review

- Round 1: Done
