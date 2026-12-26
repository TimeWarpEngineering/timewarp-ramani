# RR-machine-read-03 by gpt-6.3-astra (reviewer-codex)

RR-machine-read-03 Uphold

**Violation, constructed.** All four cases are supported. The round-one uncertainty about the extended property pattern is resolved.

- `machine-interpreter.arguments.cs:225–259` accepts static `async void` method groups without checking `IsAsync`. `state-builder.cs:121` accepts `Action<TContext>`, so an entry can return before its asynchronous work completes, contrary to `machine-interpreter.activities.cs:7–8`.
- `machine-interpreter.arguments.cs:262–284` examines only `IdentifierNameSyntax`. An unqualified generic instance method or enclosing generic local function escapes detection. The generated static method cannot resolve that call.
- Lines 219–222 and 255–259 preserve lambda bodies and qualified method names without checking file-local visibility. `machine-emitter.behaviors.cs:85–109` emits them into another compilation unit.
- A targeted, in-memory `pwsh -NoProfile -NonInteractive` Roslyn 5.12.0 probe checked `GetSymbolInfo` for `Pull` in `ctx is { Pull.IsMerged: true }`. The valid expression resolved `Pull` as a non-static property with an `IdentifierNameSyntax` node under `MemberAccessExpressionSyntax`. Lines 299–312 therefore classify it as implicit `this`, leading to SM013 through lines 176–184. The full generator was not run.

The proposed remedy is sound. Limit the property-pattern exemption to the matched member path so genuine captures inside subpatterns remain detectable. Add regression cases for all four forms, including a valid extended property pattern that compiles without SM013.

ORACLE_RESULT: Done

Status: complete
