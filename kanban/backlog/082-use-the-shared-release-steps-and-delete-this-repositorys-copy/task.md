# Use the shared release steps, and delete this repository's copy

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 062
- TimeWarpEngineering/timewarp-nuru#647

This waits for the next release of `TimeWarp.Nuru.DevCli`, which has the shared release pipeline (TimeWarpEngineering/timewarp-nuru#647). Steven decides about releases.

## Checklist

- [ ] **RR-hosts-07:** The release pipeline is a hand copy that several repositories carry.

## What to do

- **Change:** call the shared steps, and keep only this repository's package rules.

## Findings

### RR-hosts-07

- **Where:** `D/endpoints/workflow-command.release-gate.cs`, `workflow-command.release.cs` and `workflow-command.release-publish.cs`, about 600 lines together.
- **Fix:** move the shared steps into `TimeWarp.Nuru.DevCli`, next to the promotion code that is already there. Keep only this repository's package rules here. That work belongs to timewarp-nuru.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T27 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
