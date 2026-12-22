# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f0652f02696a63320412c2b6f2f1403f947c3b34..17918204780e3a599f6841ae721c8086f34afd75
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: .editorconfig:431

Opportunity. The sdk-roslyn ceiling follows the SDK selected on the machine, but the comment at Directory.Packages.props:12-15 says the CSharp pin must stay at or below the Roslyn version in the oldest .NET 11 SDK that global.json accepts (11.0.100, rollForward latestFeature). Trigger: a later SDK with a newer Roslyn is installed and audit --fix raises the CSharp pin while global.json still accepts 11.0.100. This does not happen today, because the recorded Roslyn version is 5.12 for both 11.0.100 and 11.0.101. Impact: a consumer on the older SDK could not load the generators. Fix: raise the global.json minimum in the same change that raises the CSharp pin. Recurrence: a Ganda ceiling that reads the global.json minimum SDK would enforce it. Wontfix rationale: the task explicitly asks for the selected-SDK rule, and it already defers 5.13.0, so nothing is wrong in the current state.

## Reviewer summary

Reviewed task 055 at 1791820. The product change is one audit setting in the root .editorconfig, which caps the exact package Microsoft.CodeAnalysis.CSharp at the selected SDK's Roslyn version, plus a source version change from 1.0.0-beta.34 to 1.0.0-beta.35. The setting matches the syntax in Ganda's package-pin-currency documentation and the same line already used in timewarp-muundo. The exact ID is the right scope: CSharp is the only compiler-coupled package referenced, and Analyzers and BannedApiAnalyzers stay independent. The version change comes from the audit's released-version check, and v1.0.0-beta.34 is already released, so it is expected. The implementer restatement matches the task, with no misread. No finding is open. One nit is recorded as wontfix: the ceiling follows the selected SDK, while the pin comment names the oldest accepted SDK. Both are Roslyn 5.12 today. I read the recorded build, test, audit, outdated and wave dry-run results and did not rerun them. I added the review disposition to work.md under Results and left it unstaged. Follow-up: when a later SDK brings a newer Roslyn, raise the global.json minimum in the same change that raises the CSharp pin.
