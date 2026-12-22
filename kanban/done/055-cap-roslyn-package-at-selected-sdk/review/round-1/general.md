# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f0652f02696a63320412c2b6f2f1403f947c3b34..17918204780e3a599f6841ae721c8086f34afd75
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: .editorconfig:431

Opportunity. The sdk-roslyn ceiling follows the SDK selected on the machine, but the comment at Directory.Packages.props:12-15 says the CSharp pin must stay at or below the Roslyn version in the oldest .NET 11 SDK that global.json accepts (11.0.100, rollForward latestFeature). Trigger: a later SDK with a newer Roslyn is installed and audit --fix raises the CSharp pin while global.json still accepts 11.0.100. This does not happen today, because the recorded Roslyn version is 5.12 for both 11.0.100 and 11.0.101. Impact: a consumer on the older SDK could not load the generators. Fix: raise the global.json minimum in the same change that raises the CSharp pin. Recurrence: a Ganda ceiling that reads the global.json minimum SDK would enforce it. Wontfix rationale: the task explicitly asks for the selected-SDK rule, and it already defers 5.13.0, so nothing is wrong in the current state.

## Reviewer notes

Reviewed the full diff against origin/master, the task spec, the implementer restatement and the recorded results. Checked every CodeAnalysis pin and reference in the props and project files: both generators, the packable Roslyn reader and two test projects reference CSharp, and the two generators also reference Analyzers. This matches the implementer's notes. Checked the ceiling syntax and the sdk-roslyn behavior against Ganda's package-pin-currency documentation, and the same setting in timewarp-muundo and timewarp-source-generators. The setting sits under the existing [ganda.audit] section and other settings are unchanged. The local nuspecs for Analyzers 5.12.0 and 5.13.0 both declare developmentDependency, which supports leaving it out of the ceiling. The implementer's reflection evidence about its Roslyn 4.12 references was read, not repeated. The beta.35 version is justified because v1.0.0-beta.34 is already released. The recorded build, 575, 219 and 20 passing tests, 46 audit checks, and outdated and wave dry-run results cover the change; none were rerun. Concluded that the change is correct and meets the task, with one non-blocking nit.
