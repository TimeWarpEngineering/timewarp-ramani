# Correct the documentation, notices and demo comments

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-11:** Documentation drift: a sample that does not compile, and comments that describe earlier code.

## What to do

- **Change:** correct the four rows of RR-hosts-11 that are not under `source/timewarp-ramani-taratibu/`.
- **Done when:** a test compiles the example in `documentation/refusals-and-exhaustiveness.md`.
- **Separate:** open task 050 covers the version bump text in the releasing guide.

## Findings

### RR-hosts-11

- **Fix:** correct the texts. The three `J/` rows are not needed if question 1 ends in deletion.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T24 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
