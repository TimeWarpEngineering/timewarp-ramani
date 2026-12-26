# Confirm, then fix, the rejected refusal factory

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-machine-read-02:** A refusal factory that uses a generated member is rejected as "not a Ramani builder call".

## What to do

- **First step:** write a failing generator test for `.Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")`. If the test passes without a change, the finding is wrong and the task ends there.
- **Why:** the challenge could not settle this finding. A later compiler check supports it, but the generator itself was never run.
- **Change:** when several overloads fit, a lambda selects the one that takes a delegate.
- **Reach:** no product uses this overload today.

## Findings

### RR-machine-read-02

- **Where:** `G/interpreter/machine-interpreter.cs:312-326` (`ResolveCall`); `G/interpreter/machine-interpreter.dispatch.cs:77-91` (the message and the stop); `R/state-builder.refusals.cs:72`, `:81` (the two overloads).
- **Fix:** when several candidates fit, use the argument's syntax: a lambda selects the overload with a delegate parameter. Correct the Design sentence.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T15 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
