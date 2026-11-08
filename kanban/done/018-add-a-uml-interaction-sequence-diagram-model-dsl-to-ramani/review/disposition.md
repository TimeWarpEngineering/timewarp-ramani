# Disposition — task 018

**Date:** 2026-11-09
**Outcome:** clean
**Rounds:** 3
**Final open count:** 0

## Summary

Three rounds, one general reviewer each. Round 1 raised M1 to M7 (3 bugs, 1 suggestion, 3 nits). Round 2 found all
seven fixed and raised M8 (bug, activations not stacked) and M9 (suggestion, restore between seq, strict, and par
operands). Round 3 found M8 and M9 fixed in `7633911` and raised nothing new. Final count: 4 bugs, 2 suggestions,
and 3 nits, all fixed. None are wontfix.

## Exception log (if accepted-exceptions)

None.

## Escalations

- None.

## Follow-up (optional, not a finding)

- The emitter could track activations by execution, not by count. That would draw a reply placed after an alt,
  whose call only one operand sends, as closing its own bar. See `review/round-3/general.md`, Observations.
