# Glossary — task 008

Terms this change uses in two ways.

| Term | Meaning here |
|------|----------------|
| Ignored | `MachineStepOutcome` member for a UML discard: no transition, deferral, or refusal matched. The member was named `Discarded` before this task. |
| Discarded | The journal JSON string for `Ignored` (`"Discarded"`, via `JsonStringEnumMemberName`). Not a current C# enum member. Older rows still read back. |
| Refused | `MachineStepOutcome` member for an explicit `.Refuse<T>(reason)` or `.RefuseOthers(...)`. `MachineStep.Reason` and the journal `"reason"` field carry the text. Wire string is `"Refused"`. |
| SignalsHandledIn | Signal types that have a transition from the state. Refusals are not in this list. |
| SignalsRefusedIn | Signal types of the state's `.Refuse<T>()` rows. |
| RefusesOthers | Whether the state declares `.RefuseOthers(...)`. |
