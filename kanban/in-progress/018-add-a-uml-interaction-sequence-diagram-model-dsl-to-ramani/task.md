# Add a UML interaction (sequence diagram) model DSL to Ramani

## Goal (implementer restatement)

Add a fluent UML 2.5.1 Interaction model (chapter 17), the shape behind a sequence diagram, as its own package beside the class-model DSL. `Interaction.Named("...").Build()` returns an immutable `InteractionDefinition`. The model covers lifelines (optionally typed by a class in a bound `ClassModelDefinition`), messages (synchronous call, asynchronous signal, reply, create, delete, plus found and lost), derived message occurrences and execution specifications, combined fragments for every listed operator with guarded operands, interaction uses, state invariants, and gates. `DefinitionValidator` rejects an ill-formed model with one id per rule, `IN001` through `IN009`, and each id has a failing-input test. `SequenceDiagram.Emit` writes Mermaid `sequenceDiagram` text (participants, the listed arrows, activation, fragments, rect, and notes). Importing Mermaid text is out of scope. The journal-entry posting flow (client, ledger, chart of accounts, journal, with an alt for balanced versus unbalanced) is the example, and trace tests play that alt the way a machine trace sends a signal and checks the result. Notes record the package `TimeWarp.Ramani.Interactions` and the open questions. A Pele adapter is not part of this walk. `ganda repo audit` passes, the C# follows tw-csharp, and each file stays under 500 lines. Opening the pull request and waiting on CI belong to the host, not this walk.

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

- [x] Read `ClassModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [x] Write the posting-flow example first, as the target the DSL must express
- [x] `uml/` types for lifelines, messages, occurrences, fragments, operands, uses, gates
- [x] Builder and `InteractionDefinition`
- [x] Validator rules with failing-input tests
- [x] Mermaid `sequenceDiagram` emitter with text fixtures
- [x] Traces-as-tests for the example
- [x] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Notes

- Package layout: `TimeWarp.Ramani.Interactions` in `source/timewarp-ramani-interactions`,
  namespace `TimeWarp.Ramani.Interactions`, UML types under `uml/`. Tests and the posting
  example live in `tests/timewarp-ramani-interactions-tests`. The package references
  `TimeWarp.Ramani.Classes` so a lifeline can name a class. It is packable and ships on
  the org GitHub Packages feed only. It is not in `NuGetOrgPackageIds`: the public-package
  check allows a dependency on `TimeWarp.Builder` alone, and this package also depends on
  `TimeWarp.Ramani.Classes`. It does not depend on Pele or Taratibu. A
  `TimeWarp.Ramani.Interactions.Pele` adapter waits on pele 008 and is not in this task.
  Add this task's id to pele 008 `## Depends on` once this merges.
- Related: task 001 (class DSL), pele 005 (model-only decision).
- Open questions:
  - Mermaid import is a follow-up. This task only emits `sequenceDiagram` text.
  - `par` traces concatenate the operands in order. They do not enumerate interleavings.
  - A `break` stops the enclosing operand. It does not cancel later iterations of a loop
    that contains that break.
  - A message signature is the message name. There is no parameter list.
  - Create and delete stay in the participant header. The emitter writes `->>` for create
    and `-x` for delete and lost. It does not emit Mermaid `create participant` or `destroy`.
  - A found message with no matching gate is drawn from a participant named `Found`. A lost
    message uses the gate name when one is registered for that message.
  - `IN009` checks classes on the bound model. It does not accept an enumeration as a
    lifeline type.
  - General ordering, coregions, and time constraints are outside this spike.
  - nuget.org for this package waits until the public-package check allows a dependency
    on `TimeWarp.Ramani.Classes`.

## Results

`Interaction.Named` builds an immutable `InteractionDefinition` for a UML 2.5.1 interaction. The posting example is client, ledger, chart of accounts, and journal, with an alt for balanced versus unbalanced. `SequenceDiagram.Emit` writes the Mermaid fixtures `fixtures/posting.mmd` and `fixtures/coverage.mmd`. Traces play both alt operands. Rules IN001 through IN009 each have a failing-input test. The package is `TimeWarp.Ramani.Interactions` in `source/timewarp-ramani-interactions`. It is packable and stays off nuget.org because it depends on `TimeWarp.Ramani.Classes`. The readme, the release guide, and the publish comment say that, and they do not describe this package as a Pele or Taratibu dependency. The pull request stays for the host open-pr node.

`./bin/dev test` passed 741 tests, 21 of them in `timewarp-ramani-interactions-tests`. `dotnet build tools/dev-cli/dev.cs` succeeded.

### How to validate

Smoke: `./bin/dev test`

Expect: 741 tests pass, including 21 in `timewarp-ramani-interactions-tests`. The balanced trace is Post, ResolveAccounts, Accounts, Record, Recorded, Posted. The unbalanced trace is Post, ResolveAccounts, Accounts, Rejected, and the ledger note is `entry stays draft`. Executions include `Post/Posted` on ledger, `ResolveAccounts/Accounts` on chart, and `Record/Recorded` on journal. IN001 through IN009 throw, and each message starts with its rule id. A lifeline added after `Build` is absent from the definition. A call on a completed operand throws. `fixtures/posting.mmd` and `fixtures/coverage.mmd` match `SequenceDiagram.Emit`. `ganda repo audit` exits 0.

## Session

- Implementation: 01a1bcbf-26a7-7d60-b0e0-211e9bde4686 (2026-11-09). `./bin/dev test` passed 741 tests. `ganda repo audit` passes (40 checks, 1 skipped). `ganda repo audit --fix --checks vscode-window-icon` wrote the gitignored `.vscode/settings.json`. Task 010 keeps that file untracked.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1bcbf-26a7-7d60-b0e0-211e9bde4686, max-turns 500, Done — 2026-11-08T20:31:51Z
