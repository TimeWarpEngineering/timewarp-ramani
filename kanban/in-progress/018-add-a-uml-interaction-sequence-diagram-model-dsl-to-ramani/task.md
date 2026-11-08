# Add a UML interaction (sequence diagram) model DSL to Ramani

## Goal (implementer restatement)

Ship a fluent UML 2.5.1 interaction model, the shape behind a sequence diagram, as `TimeWarp.Ramani.Interactions` beside the class-model package. `Interaction.Named(...).Build()` returns an immutable `InteractionDefinition` with lifelines (optionally typed by a class on a bound class model), messages (call, signal, reply, create, delete, found, lost), derived occurrences and execution bars, combined fragments for every listed operator, guarded operands, interaction uses, state invariants, and gates. `DefinitionValidator` rejects an ill-formed model under `IN001` through `IN009`, and each id has a failing-input test. `SequenceDiagram.Emit` writes Mermaid `sequenceDiagram` text only. The posting example (client, ledger, chart, journal, alt on balanced versus unbalanced) has trace tests. Notes record the package layout. A Pele adapter is out of scope. Audit passes, files stay under 500 lines, and the host opens the pull request.

This fix pass makes that model hold up under the round-1 review. The emitter restores activation at each later operand so Mermaid does not deactivate an inactive lifeline, spans a note across the first and last covered lifeline, and keeps found and lost ends off any declared lifeline. A trace `break` stops only its enclosing operand. `IN003` and `IN004` ignore events that sit in different operands of the same alt. An else guard that is the word else is not written twice. `Cover` is not part of the public authoring surface.

This fix pass corrects the activation tracker from the round-2 review. A second execution on a lifeline that is already active, such as a callback or a recursive call, stacks another bar, and a deactivate is written only while that lifeline's count is above zero. Later operands restore those counts only when the operands are alternatives: alt, opt, break, and critical. Seq and strict run in order, so a bar that starts in one operand and finishes in the next stays open across the boundary. Par is concatenated the same way traces concatenate it, and it does not restore. A nested-callback case in the coverage fixture stays on the activation walk and the Mermaid parse.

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
- [x] Fix round-1 findings M1 through M7
- [x] Fix round-2 findings M8 and M9
- [ ] PR open, CI green

## Review

- Round 1: fixed in this pass — M1 through M7.
- Round 2: fixed in this pass — M8 (stacked activations) and M9 (no restore between seq, strict, or par operands). Round 3 is the host review node. See `review/round-2/merged.md`.
- Round 3: Done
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
  - A `break` stops the enclosing operand. Alt and opt consume that break, so a message
    after the alt or opt still plays. A break at the top level stops the rest of the
    interaction. A break does not cancel later iterations of a loop that contains it.
  - A message signature is the message name. There is no parameter list.
  - Create and delete stay in the participant header. The emitter writes `->>` for create
    and `-x` for delete and lost. It does not emit Mermaid `create participant` or `destroy`.
  - A found message with no matching gate is drawn from participant id `[found]` (alias
    `found`). A lost message with no gate uses `[lost]` (alias `lost`). A registered gate
    name is used instead. Those ids are not identifiers, so they stay distinct from a
    lifeline named Found or Lost.
  - IN003 and IN004 do not compare events that sit in different operands of the same alt.
    An event outside that alt still orders against both operands.
  - Activation bars are counted per lifeline. A callback or a recursive call stacks another
    bar. One message opens or closes a lifeline once, so two alternative replies to one call
    do not stack at that call. Alt, opt, break, and critical restore the entry counts on each
    later operand. Seq, strict, and par leave the counts alone, so a bar can cross those
    operands.
  - `IN009` checks classes on the bound model. It does not accept an enumeration as a
    lifeline type.
  - General ordering, coregions, and time constraints are outside this spike.
  - nuget.org for this package waits until the public-package check allows a dependency
    on `TimeWarp.Ramani.Classes`.

## Results

`Interaction.Named` builds an immutable `InteractionDefinition` for a UML 2.5.1 interaction. The posting example is client, ledger, chart of accounts, and journal, with an alt for balanced versus unbalanced. `SequenceDiagram.Emit` writes the Mermaid fixtures `fixtures/posting.mmd` and `fixtures/coverage.mmd`. The else operand of the posting alt activates `ledger` again before `Rejected`, so Mermaid's single timeline does not deactivate an inactive participant. Notes and ref frames name the first and last covered lifeline in declaration order. A found or lost end with no gate uses `[found]` or `[lost]`. An else guard equal to `else` is written once. `Cover` is internal. A trace break inside an alt or opt stops that operand only. IN003 and IN004 skip events in different operands of the same alt. A callback stacks a second activation on the lifeline that is already active, and the outer reply still deactivates. That nested case is in `fixtures/coverage.mmd`. Seq, strict, and par leave an open bar in place across operands. Alt and critical restore the counts from the fragment entry, so a bar opened in one operand is closed before the next. One message still opens or closes a lifeline once, so the two replies to `Post` do not stack two bars on that call. The package is `TimeWarp.Ramani.Interactions` in `source/timewarp-ramani-interactions`. It is packable and stays off nuget.org because it depends on `TimeWarp.Ramani.Classes`. The pull request stays for the host open-pr node.

### How to validate

Smoke: `./bin/dev test`

Expect: 753 tests pass, including 33 in `timewarp-ramani-interactions-tests`. The balanced trace is Post, ResolveAccounts, Accounts, Record, Recorded, Posted. The unbalanced trace is Post, ResolveAccounts, Accounts, Rejected. A break inside an alt operand that sends `halted`, followed by a top-level `after`, plays `halted, after`. A delete in one alt operand and a signal in the other builds. A create in each alt operand builds. A callback `c1`, `c2`, `c3` with replies `r3`, `r2`, `r1` writes two `activate b` lines and two `deactivate b` lines, and the outer deactivate follows `r1`. A call in the first operand of seq, strict, or par and its reply in the next keeps `deactivate` after the reply. The same span in alt or critical deactivates before the reply. `fixtures/posting.mmd` and `fixtures/coverage.mmd` match `SequenceDiagram.Emit`, the activation walk never deactivates an inactive participant, and Mermaid 11 parses both fixtures (`parsed 2/2`) when `tests/mermaid-parse` is installed. `ganda repo audit` exits 0.

### Review

Round 1 findings M1 through M7 are fixed. Counts after that fix: 3 bugs, 1 suggestion, and 3 nits, all fixed. Paths: `review/review-framework.md`, `review/round-1/general.md`, and `review/round-1/merged.md`.

Round 2 (general, effort 3) re-verified M1 through M7 as fixed and raised M8 and M9. This pass fixes both. M8 counts activations per lifeline, so a callback writes a second `activate` and the outer reply still writes `deactivate`. M9 restores those counts only for alternative operands (alt, opt, break, critical). Seq, strict, and par do not restore. Par is concatenated, matching the trace player. Counts after this pass, pending round 3: the two round-2 findings are fixed in the tree. Paths: `review/round-2/general.md` and `review/round-2/merged.md`.

Round 3 (general, effort 2) reviewed the fix delta `942fba3..7633911`. It verified M8 and M9 as fixed and raised no new findings. Final counts over all three rounds: 4 bugs, 2 suggestions, and 3 nits. All are fixed, none are open, and none are wontfix. **Disposition: clean.** One optional follow-up is not a finding: tracking bars per execution, not per count, would draw a reply placed after an alt, whose call only one operand sends, more faithfully. Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, and `review/disposition.md`.

## Session

- Implementation: 01a1bcbf-26a7-7d60-b0e0-211e9bde4686 (2026-11-09). `./bin/dev test` passed 741 tests. `ganda repo audit` passes (40 checks, 1 skipped). `ganda repo audit --fix --checks vscode-window-icon` wrote the gitignored `.vscode/settings.json`. Task 010 keeps that file untracked.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1bcbf-26a7-7d60-b0e0-211e9bde4686, max-turns 500, Done — 2026-11-08T20:31:51Z
- Review oracle round 1: Claude Opus 5.5 (claude-opus-5-5), effort 3, roster general, 2026-11-09. Ran `dotnet test` on the interactions tests (21 passed), `ganda repo audit` (passes), Mermaid 11 parse probes, and trace and validator probes. Result: 7 open findings. A fix pass is needed.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e3168321-8b16-4fef-a371-807344123ab1, max-turns 200, artifacts general.md, merged.md — 2026-11-08T20:36:41Z
- Fix pass (implement-fix-2): M1 through M7, 2026-11-09. Interaction tests passed (30, including Mermaid 11 parse of both fixtures). State-diagram Mermaid parse still passed.
- Review oracle round 2: Claude Opus 5.5 (claude-opus-5-5), effort 3, roster general, 2026-11-09. Scope was the fix delta `0cbe1dc..942fba3`. Ran `dotnet test` on the interactions tests (30 passed, including the Mermaid 11 fixture parse) and `ganda repo audit` (passes). Six probe models were parsed with Mermaid 11. Result: M1 through M7 verified fixed, and M8 (bug) and M9 (suggestion) are open. A fix pass is needed.
- Fix pass (implement-fix-3): M8 and M9, 2026-11-09. Activation counts stack a callback. Seq, strict, and par keep a bar across operands. Alt and critical still restore. `./bin/dev test` passed 753 tests (33 interaction tests, including the Mermaid 11 fixture parse). `ganda repo audit` passes (40 checks, 1 skipped).
- Review oracle round 3: Claude Opus 5.5 (claude-opus-5-5), effort 2, roster general, 2026-11-09. Scope was the fix delta `942fba3..7633911`. Ran `dotnet test` on the interactions tests (33 passed, including the Mermaid 11 fixture parse), `ganda repo audit` (passes), and six probe models (Mermaid 11 parsed all six), plus a negative control that the parser rejects. Result: M8 and M9 verified fixed, no new findings, and disposition clean.
