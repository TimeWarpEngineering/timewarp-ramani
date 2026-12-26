# Record who the interaction DSL is for

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 078

## Decisions

- The interaction DSL stays, and its intended use is written down. Until there is a user, only unused code is deleted.

## Checklist

- [ ] **RR-uml-dsls-15:** Evidence gap: no org repository uses the interaction DSL.
- [ ] **RR-uml-dsls-03:** Constructed: A trace includes `neg` messages and every `critical` option.
- [ ] **RR-uml-dsls-04:** Constructed: The interaction rules treat only `alt` as exclusive, and forget `break` and replies.
- [ ] **RR-uml-dsls-05:** Constructed: `Fragment` accepts shapes that the trace then drops.
- [ ] **RR-uml-dsls-06:** Constructed: Names that match nothing, and repeated relationships, are accepted.
- [ ] **RR-uml-dsls-09:** An interaction is a tree, but it is stored as flat lists.
- [ ] **RR-diagrams-03:** Constructed: Two lifelines of the same class look the same.

## What to do

- **Either way:** write the intended use in a Design region.
- **Only with a user:**
  - Store the interaction as a tree. Then fix `neg` and `critical`, the exclusive fragments, the operator enum and the unknown names.
  - Draw a lifeline as `name : Class`.

## Findings

### RR-uml-dsls-15

- **Where:** `I/` (30 files, 2945 lines), plus `IPELE/`, a Blazor component, a static reader and a DevTools reader.
- **Fix:** until there is a user, make only deletions here (RR-uml-dsls-08 and -10), and do not extend the DSL. Record the intended use in the Design region of `I/interaction.cs`.

### RR-uml-dsls-03

- **Where:** `I/interaction-trace.cs:135-136` and `:221-237`.
- **Fix:** skip `neg`. Allow one operand in `critical`, as UML does, or play it like `alt`. List every operator in the switch, so that a new one needs a decision.

### RR-uml-dsls-04

- **Where:** `I/definition-validator.messages.cs:205-236` (`ExclusiveAlt`) and `:71-103` (`CheckReplies`); `I/sequence-diagram.cs:317-338`; `IPELE/sequence-diagram-writer.cs:256-279`.
- **Fix:** one method that says whether two events can happen in the same run. Use it in IN002, IN003 and IN004. In the writers, restore the open bars after a `break` ends.

### RR-uml-dsls-05

- **Where:** `I/interaction-builder.fragments.cs:46`; `I/operand-builder.cs:121`; `I/interaction-trace.cs:185-192`; `I/trace-scenario.cs:44-47`.
- **Fix:** - Let `Fragment` accept only the operators that have no method of their own, through a smaller enum. Leave out `Ref`, because `Use` covers it.
  - Make "else" a property of the operand that only `FragmentBuilder.Else` sets. Five places compare the text today: `I/fragment-builder.cs:33`, `I/trace-scenario.cs:44`, `I/interaction-trace.cs:153`, `I/sequence-diagram.cs:323` and `IPELE/sequence-diagram-writer.cs:264`.

### RR-uml-dsls-06

- **Fix:** add gates to IN001, and refuse a gate named like a lifeline. In both `Play` methods, throw for a name the model does not have. Refuse a repeated include, extend, association or generalization in the builder.

### RR-uml-dsls-09

- **Where:** `I/interaction-definition.cs:87-99`; `I/uml/combined-fragment.cs`, `message.cs`, `interaction-use.cs` and `state-invariant.cs`.
- **Fix:** give each operand, and the interaction, one ordered list of items. An item is a closed union of message, fragment, use and note. The builder already creates them in this order.

### RR-diagrams-03

- **Where:** `IPELE/sequence-diagram-writer.cs:51`, and its Design at `:6`. The Mermaid writer does the same (`source/timewarp-ramani-interactions/sequence-diagram.cs:123-129`).
- **Fix:** draw `name : Class`, as UML does and as the object diagram already does (`CPELE/object-diagram-writer.cs:49`). The snapshots of the posting flow change.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Do only the part under "Either way".

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T35 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
