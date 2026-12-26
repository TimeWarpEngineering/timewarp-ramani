# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a9eec5c0f53d1b699d579827a450367935160ecd..122a1ac3d995c9d3fabf7e2b8521011331b19cb7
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


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-usecases/definition-validator.cs:8

Opportunity. The Design region that defines UC002 still says the cycle graph takes 'an extend from the extension to the extended case'. This change reversed that edge at definition-validator.graphs.cs:47, so the rule's own statement now contradicts the code. Trigger (produced): anyone reading the UC002 definition. Impact: Design is an intent source, so a later reader could turn the edge back and restore RR-uml-dsls-01. Fix: change lines 8-9 to say an extend runs from the extended case to the extension, the direction a run follows. Leave use-case-diagram-writer.cs:9 alone, because it describes the drawn UML arrow and is correct. Recurrence: CycleThroughIncludeAndExtend_Should_FailUc002 already pins the behavior.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-usecases/use-case-model-builder.cs:14

Opportunity. The Design says relationship ends are not resolved here, 'so a test can build any ill-formed shape and read the rule that refuses it'. Associate, Include, Extend and Generalize now throw on a repeated relationship, so a repeat cannot be built and has no UC rule. Trigger (produced): a reader of this Design. Impact: the text is no longer true, and the definition of a repeated extend (same ends, same ordered points, same condition) is recorded only in the task's work.md. Fix: add a sentence to the Design saying a repeated relationship throws at declaration, and what makes an extend a repeat. Limit the 'any ill-formed shape' claim to unresolved ends. Recurrence: none needed.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-packages/package-conformance.cs:270

Opportunity. The comment '// PK012 blocks inherited allowances across an isolated boundary. Direct edges remain explicit.' sits inside the AllowedTargets method body. The comment convention (tw-csharp, tw-agent-context-regions, TWA0053) allows comments only in the Purpose, Design and Open Questions regions. In a scan of source/, the only other comment outside a region was the RS2008 suppression note in class-model-diagnostics.cs. Trigger (produced): this line. Impact: the file's Design region does not say that AllowedTargets also feeds the PK005 cycle graph, or that it drops inherited targets blocked by isolation. Fix: move the sentence into the Design region, add that PK005 uses the same allow set, and delete the inline comment. Recurrence: TWA0053, once this repository turns it on.

## Reviewer summary

Round 1 review of task 077 at 122a1ac. I found no behavior defects. Three comment corrections are open: one suggestion and two nits.

What I checked:
- **UC002:** the extend edge now runs from the extended case to the extension, the same way `UseCaseTrace.Play` runs it. The visiting set throws on re-entry. The test that pinned the old direction now uses the model from the finding.
- **PK005:** the cycle graph is built from `AllowedTargets`. Inherited edges keep their original cycle mark, and inherited edges that PK012 blocks are left out.
- **Names and repeats:** gates are part of IN001, both `Play` methods throw on unknown names, and the use case builder refuses repeated relationships.
- **Packages:** `PackageViolation` carries the observed edge. `because:` is stored on `Dependency` and survives static replay.

I also read this repository's sample and test models, and the models in timewarp-architecture and timewarp-jenzi. By reading, none of them should newly fail the stricter rules. Muundo only reads `PackageViolation`, so the added constructor parameter does not break it.

The restated goal matches the task, so I recorded no misread. I ran no build, tests, audit or targeted command. The recorded results show a passing build, the five changed fixtures passing and a passing audit. The full test suite was not run locally and is left to CI.

The open findings:
- **M1:** the UC002 Design text still states the old extend direction.
- **M2:** the use case builder's Design does not mention the new refusal of repeats.
- **M3:** the PK012 inheritance rule is in a comment inside a method, outside the Design region.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
