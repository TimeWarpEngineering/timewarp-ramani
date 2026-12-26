# Give only a release job the right to publish, and run CI for every packed file

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-01:** Pull request code runs with the permission that can get a NuGet publish key.
- [ ] **RR-hosts-04:** Constructed: a merge that changes only packed root files gets no CI run, so it cannot be released.

## What to do

- **Change:** split `.github/workflows/workflow.yml` into two jobs. Only the release job gets `id-token: write`, and it never builds pull request code. timewarp-pele already has this split.
- **Also:** replace the push `paths` list with `paths-ignore: ['kanban/**']`.
- **Limit:** a pushed branch can still edit the workflow file. Only a GitHub environment named in the NuGet policy stops that. Someone with access to NuGet.org has to set it, and nobody has checked the policy yet.
- **Done when:** a pull request run has no `id-token` permission, and a release still publishes.

## Findings

### RR-hosts-01

- **Where:** `W:51-56`. The workflow has one job, `ci`, and it has `id-token: write` for every event, including `pull_request`.
- **Fix:** copy Pele's split. A `release` job is the only one with `id-token: write` and never builds pull request code. The `ci` job keeps `contents: read`.

### RR-hosts-04

- **Where:** `W:15-24`; `.tools/timewarp/dev-cli/dev.jsonc:9-11`.
- **Fix:** replace the push `paths` list with `paths-ignore: ['kanban/**']`. This matches the rule `dev release` uses, and no list has to be kept in step.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T1 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
