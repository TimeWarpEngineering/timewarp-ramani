# Make `verify-samples` publish and run the AOT sample

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-02:** `verify-samples` always reports success, and nothing publishes the AOT sample.

## What to do

- **Change:** the command publishes `samples/ramani-aot-host`, runs it and returns its exit code. `dev workflow` then calls it. If that is too slow for pull requests, run it on `master` only.
- **Keep:** the command name, because `ganda repo audit` requires it.
- **Done when:** a broken sample makes the command fail.

## Findings

### RR-hosts-02

- **Where:** `D/endpoints/verify-samples-command.cs:25-30`. The handler prints "Samples verified successfully!" and does nothing else.
- **Fix:** make the command publish the AOT host, run it, and return its exit code. Then call it from `dev workflow`. If AOT publish is too slow for every pull request, run it on `master` only.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T2 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
