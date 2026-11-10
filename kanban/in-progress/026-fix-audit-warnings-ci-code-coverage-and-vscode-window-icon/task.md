# Fix audit warnings: CI code coverage and vscode window icon

## Description

Clear the two ganda repo audit warnings. CI now collects Cobertura code coverage through Microsoft.Testing.Extensions.CodeCoverage (18.12.0) and uploads artifacts/coverage; the .vscode/settings.json window icon warning was already satisfied after audit --fix.

## Checklist

- [x] ci-code-coverage: dev-cli test collects coverage, package reference added, workflow uploads coverage artifact
- [x] vscode-window-icon: .vscode/settings.json present; audit passes

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-10)
- Audit fix: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-11)

## Notes

[Additional context]
