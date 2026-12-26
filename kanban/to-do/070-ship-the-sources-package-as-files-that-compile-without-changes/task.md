# Ship the Sources package as files that compile without changes

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-class-generator-03:** The only consumer of the Sources package has to rewrite the files before it can compile them.

## What to do

- **Change:** when the package is packed, name the files `.g.cs` and add the header. Do not add the header to the source files, because it would turn off this repository's analyzers.
- **Done when:** `dev pack` fails for a shipped file without the header.

## Findings

### RR-class-generator-03

- **Where:** `S/timewarp-ramani-classes-generators-sources.csproj:27-30`; the workaround is in `ARCH/source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj:17-20` and `:36-62`.
- **Fix:** add the two header lines when the package is packed, and ship the files as `.g.cs`. Do not put the header in the source files, because it would turn off this repository's own analyzers for them. The consumer can then delete its target.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T12 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
