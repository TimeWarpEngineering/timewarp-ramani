# Add a UML interaction (sequence diagram) model DSL to Ramani

## Description

Ramani is the home for TimeWarp's UML modeling DSLs: behavioral state machines
(`TimeWarp.Ramani`, UML 2.5.1 chapter 14) and class models (`TimeWarp.Ramani.Classes`,
chapters 9 to 11, task 001). This task adds the third kind: a **UML 2.5.1 Interaction**
(chapter 17), the model behind a sequence diagram, authored as fluent C# the same way
`Machine.Named(...)` and `ClassModel.Named(...)` are.

Why now: TimeWarp.Pele is model-only (pele task 005). Pele renders a model that Ramani
builds and does not parse Mermaid text. The Pele sequence renderer (pele task 008, in
backlog) therefore waits on this model. Ramani owns the model, its conformance rules, and
Mermaid import/export for the family; Pele owns the SVG.

Scope is the shape, not the whole chapter, mirroring the class-model spike (task 001).

## Requirements

- Fluent builder `Interaction.Named("...")` producing an immutable `InteractionDefinition`,
  mirroring `ClassModel.Named(...).Build()` in style, naming, immutability after `Build`,
  and conformance-test layout.
- UML types under `uml/` (one file each, like `source/timewarp-ramani-classes/uml/`):
  `Lifeline` (optionally typed by a class from a `ClassModelDefinition`), `Message`
  (synchronous call, asynchronous signal, reply, create, delete; found and lost messages),
  `MessageOccurrence`/`ExecutionSpecification` (activation bars), `CombinedFragment` with
  `InteractionOperator` (alt, opt, loop, par, break, critical, neg, ref, seq, strict,
  ignore, consider) and `InteractionOperand` with a guard, `InteractionUse` (ref to another
  interaction), `StateInvariant` (note on a lifeline), `Gate`.
- `DefinitionValidator` rules, one id per rule (`IN001`…), each with a failing-input test:
  a message's sender and receiver are lifelines of this interaction; a reply pairs with an
  earlier synchronous message on the same lifelines; a message to a deleted lifeline after
  its destruction is illegal; a create message is the first event on its lifeline; operands
  do not overlap and `alt`/`opt`/`break` operands carry guards; `loop` bounds are
  well-formed; an `InteractionUse` names an existing interaction and is acyclic; a lifeline
  typed by a class names a class in the bound class model.
- Mermaid export: emit `sequenceDiagram` text for a definition (participants with
  `actor`/`participant`, `->>`/`-->>`/`-)`/`-x`, `activate`/`deactivate`, `alt`/`else`,
  `opt`, `loop`, `par`/`and`, `break`, `critical`/`option`, `rect`, `note`), following the
  `mermaid-emitter.cs` pattern in `timewarp-ramani-generators`. Mermaid import is a
  possible follow-up and is not in this task.
- Example model with traces-as-tests: a journal-entry posting flow (client → ledger →
  chart of accounts → journal) with an `alt` on balanced vs unbalanced, exercised the way
  `worktree-gc.traces.cs` exercises a machine.
- Package layout decision recorded in Notes: proposed `TimeWarp.Ramani.Interactions`
  next to `TimeWarp.Ramani.Classes`. A `TimeWarp.Ramani.Interactions.Pele` adapter follows
  once pele 008 lands and is not in this task.
- `ganda repo audit` passes. tw-csharp conventions throughout. Files under 500 lines.

## Checklist

- [ ] Read `ClassModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [ ] Write the posting-flow example first, as the target the DSL must express
- [ ] `uml/` types for lifelines, messages, occurrences, fragments, operands, uses, gates
- [ ] Builder and `InteractionDefinition`
- [ ] Validator rules with failing-input tests
- [ ] Mermaid `sequenceDiagram` emitter with text fixtures
- [ ] Traces-as-tests for the example
- [ ] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Notes

- Downstream: pele 008 (sequence renderer) and a `TimeWarp.Ramani.Interactions.Pele`
  adapter. Add this task's id to pele 008 `## Depends on` once this merges.
- Related: task 001 (class DSL), pele 005 (model-only decision).
