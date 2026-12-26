# Delete the journal adapter

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- No product will use the journal adapter. It is deleted.

## Checklist

- [ ] **RR-hosts-05:** Constructed: `MachineJournal` accepts a machine with a do-activity, but does not journal it correctly.
- [ ] **RR-hosts-06:** Evidence gap: no org product uses the journal adapter, and its one user removed it.
- [ ] **RR-hosts-11:** Documentation drift: a sample that does not compile, and comments that describe earlier code.

## What to do

- **If no:** delete the project, its tests and its package entry.
- **If yes:** keep it. Refuse a machine with a do-activity in the constructor, correct the three comments in RR-hosts-11, and record the user in the Design.

## Findings

### RR-hosts-05

- **Where:** `J/machine-journal.cs:187-197`, `:199-233` and `:282-287`.
- **Fix:** refuse such a machine in the constructor. `IRestorableMachine` would need to say whether the machine has do-activities. Full support would be larger, and nobody needs it.

### RR-hosts-06

- **Where:** `source/timewarp-ramani-taratibu/`, published as `TimeWarp.Ramani.Taratibu`.
- **Fix:** without a planned user, delete the project, its tests and its package entry, and drop the references in ganda. With one, keep it and fix RR-hosts-05.

### RR-hosts-11

- **Fix:** correct the texts. The three `J/` rows are not needed if question 1 ends in deletion.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- ganda uses a published version, so this does not have to wait for the change there.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T31 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
