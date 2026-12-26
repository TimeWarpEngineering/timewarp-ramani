# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d128935892332a3f3485823a2bca85596dda669a..661f64b42c0a2ab1fbfc0f340e82338aadc0e0dc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-packages/definition-validator.cs:34

Violation of the comment rule, with no effect on behavior. Trigger (produced): this change adds the inline comment `// Inherited allowances require an acyclic parent chain.` inside Validate. TWA0053 is a warning by default, this repo does not switch it off, and it allows comments only in the Purpose, Design and Open Questions regions. This is the only such comment in the Packages, Interactions, UseCases, Classes and Roslyn sources. Impact: one new analyzer warning, and the Design region does not say that PK005 is skipped when PK002 fails. Fix: delete the inline comment and add a line to the PK005 entry in the Design region, for example: PK005 is not checked when PK002 fails, because the walk over inherited allowances needs an acyclic parent chain. Recurrence: TWA0053 already reports it.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: samples/ramani-blazor-demo/components/pages/Sequences.razor:11

Opportunity (documentation drift caused by this change). Trigger (produced): lines 11-12 say the parameter type is fully qualified "so the Mermaid SequenceDiagram type is not imported beside this component", but this change deletes that type. Impact: the comment gives a reason that no longer exists. Fix: delete that sentence. The qualified type names can stay. Recurrence: none needed, because the type is gone.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-ramani-interactions-tests/pele/activations.cs:18

Opportunity (lost test coverage). Trigger (produced): deleting mermaid/sequence-diagram.cs also removed FoundAndLostNames_Should_StayOffADeclaredLifeline. The activation tests moved to Pele, but this one did not, and Results does not mention it. The Pele writer states the same rule in its Design region (sequence-diagram-writer.cs:9-11): a found or lost end with no gate is the participant [found] or [lost], so a lifeline named Found or Lost stays distinct. Impact: no remaining test checks that rule. The coverage snapshot has [found], but its lost message goes to a gate, so the [lost] end is never drawn in a test. Fix: add a Pele test with lifelines Found, Lost and b, plus .Found("f", "b") and .Lost("g", "b"). Check in RamaniSequenceDiagram.ToSequenceDb that f runs from [found] to b, that g runs from b to [lost], and that Found and Lost remain separate actors. Recurrence: that test.

## Reviewer summary

The change does what the card asks, and I found no behavior bugs. Three small findings are open, so it needs one short fix pass.

What I confirmed by reading the code:
- The Mermaid sequence writer, IN005, the unused severities and the always-empty Diagnostics properties are gone, and no code still refers to them.
- The public Validate, Build and Play now share one catalog that includes collaborators.
- The loop guards that were removed are safe. Operand nesting cannot be cyclic, and the PK005 check is skipped when package nesting is cyclic (PK002).
- The activation tests now check event order against the Pele model.
- The restated goal matches the card. The card contradicts itself on whether Validate should become internal. The implementer kept it public, as task 057's final disposition says.

Open findings:
- M1: a comment that breaks the repo's comment rule (TWA0053).
- M2: a demo page comment that still mentions the deleted Mermaid type.
- M3: the test for found and lost message ends was deleted with no Pele replacement.

I ran no build, tests or audit. I relied on the recorded results: build passed, the interactions, packages and Roslyn test projects passed 32/32, 48/48 and 20/20, and the audit had 0 failures. That record covers the change.

Follow-up outside this repo: timewarp-architecture asserts on the removed PackageModelDefinition.Diagnostics at tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs:36. That line must be dropped when it takes the next Ramani.Packages version. The break is intentional, so I did not raise it as a finding. I noted it in work.md, along with the review status.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
