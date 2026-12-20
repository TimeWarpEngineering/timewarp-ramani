# DevTools provider: read a class model whose profile is declared in another file

## Description

`TimeWarp.Ramani.DevTools` draws none of `timewarp-architecture`'s class models. Measured
2026-12-20 with the ganda DevTools host (`Diagrams__RepositoryRoot` set to that repository,
provider `1.0.0-beta.32`): 16 class models listed (13 under `source/`, 3 under `tests/`), every
one marked "This model does not draw". The use case model in the same repository draws.

The diagnostics on `source/container-apps/web/features/agent-links/agent-human-links-model.cs`:

- line 16: `CM010: Class model: ApplyProfile needs one type argument that derives TimeWarp.Ramani.Classes.Profile`
- line 19 and after: `CM015: Class model: 'DomainModel.DomainProfile.AggregateRoot' is not a record that derives TimeWarp.Ramani.Classes.Stereotype`
  and the same for `Index`, `Id`, `ReadOnly`, `Column` and `JsonbStringList`.

The cause: every model there uses `.ApplyProfile<DomainModel.DomainProfile>()` and
`.Apply(new DomainModel.DomainProfile.AggregateRoot(...))`, and the profile is declared in another
file (`source/container-apps/web/platform/domain-model/domain-profile-model.cs`).
`RamaniSourceCompilation` builds a compilation from the one model file, and its Design region says
class chains get no stubs because "their readers already read through error types". A profile and
its stereotype records are the case where that does not hold.

## Requirements

- A class model whose profile and stereotype records are declared in another file of the same
  repository reads and draws, with its stereotypes and tagged values as the profile declares them.
- Pick the way and record why in `## Results`: (a) bring the declaring file into the compilation
  (the profile type's file found by name in the repository, through whatever the Diagrams contract
  can supply); (b) stub the profile and its stereotypes from syntax, as state enums and signals are
  stubbed today, and accept that tagged-value names come from the `new X(Name: value)` call sites;
  (c) ask `timewarp-dev-tools` for a wider reader contract and file that card. Acceptance does not
  depend on which.
- A profile that truly does not exist still reports CM010 and CM015. The fix must not hide a real
  error.
- A model that draws today draws the same. The provider still never builds or runs the repository.
- Check the three `tests/` models and the identity models in `source/libraries/timewarp-identity`
  (they use the same profile from another project) and say in `## Results` which draw.
- Readme of `timewarp-ramani-devtools` and the Design region of `ramani-source-compilation.cs` say
  what is and is not resolved across files.

## Acceptance criteria

- [ ] A fixture with a model in one file and its profile in another reads without CM010 or CM015 and its drawing shows the stereotypes.
- [ ] A fixture that names a profile declared nowhere still reports the diagnostics.
- [ ] Existing provider and Roslyn tests pass unchanged.
- [ ] On `timewarp-architecture`, the count of class models that draw, before (0 of 16) and after, is in `## Results`, with any that still fail and why.
- [ ] Readme and Design region updated.
- [ ] `./bin/dev build` green and tests pass.

## Checklist

- [ ] Pick the approach and record why
- [ ] Resolve a cross-file profile and its stereotypes
- [ ] Fixtures and tests
- [ ] Measure on timewarp-architecture
- [ ] Readme and Design region

## Session

- Created: 99da3f98-a2c8-4a63-9125-bcfdb5e8f32a (2026-12-20)

## Notes

- Reproduce: in `timewarp-ganda`,
  `Diagrams__RepositoryRoot=<timewarp-architecture checkout> dotnet run --project source/timewarp-ganda-dev-tools-host`,
  then open `/diagrams` and expand Class Models.
- The profile is `internal abstract class DomainProfile : TimeWarp.Ramani.Classes.Profile` with
  nested records such as `AggregateRoot`, `Entity`, `ValueObject`, `Id`, `ReadOnly`, `Column`,
  `Index`, `Owned` and `JsonbStringList`. Some derive from another stereotype record
  (`AggregateRoot : Entity`).
- The page also showed two workspace diagnostics ("Found project reference without a matching
  metadata reference") from the solution reader. They are not this card.
- Filed from `timewarp-dev-tools`, where cards 028 to 030 link diagrams to source in the Repo
  Explorer. Those cards do not wait on this one.
