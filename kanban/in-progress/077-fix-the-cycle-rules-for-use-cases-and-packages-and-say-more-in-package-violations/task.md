# Fix the cycle rules for use cases and packages, and say more in package violations

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-uml-dsls-01:** Constructed: UC002 follows an extend in the opposite direction to a run, so it misses a real cycle.
- [x] **RR-uml-dsls-02:** Constructed: PK005 misses a cycle that goes through an inherited allowance.
- [x] **RR-uml-dsls-06:** Constructed: Names that match nothing, and repeated relationships, are accepted.
- [x] **RR-uml-dsls-11:** A package violation does not say which observed edge caused it.
- [x] **RR-uml-dsls-12:** The one real package model has to work around the DSL.
- [x] **RR-uml-dsls-16:** Documentation drift: three Design regions do not match the code.

## What to do

- **UC002:** turn the extend edge round, and change the test that pins it. Keep the visiting set in `use-case-trace.cs`, let it throw, and correct its comment.
- **PK005:** build the graph from `AllowedTargets`, and keep each edge's `allowCycle` mark.
- **Use case names:** refuse unknown names and repeated relationships.
- **Packages:** add the observed edge to `PackageViolation`, and `because:` to `Depends`. Do not add the other two words from RR-uml-dsls-12.

## Findings

### RR-uml-dsls-01

- **Where:** `U/definition-validator.graphs.cs:45-48`; `U/use-case-trace.cs:81-116`, and its Design at `:13-14`.
- **Fix:** add the extend edge as extended case to extension. Change that test to the model in the trigger. The `visiting` set can then go.

### RR-uml-dsls-02

- **Where:** `P/definition-validator.cs:160-196`; the inheritance is at `P/package-conformance.cs:297-304`.
- **Fix:** build the PK005 graph from `AllowedTargets` for each package, the method the check already uses. An inherited edge keeps the mark of the edge it comes from.

### RR-uml-dsls-06

- **Fix:** add gates to IN001, and refuse a gate named like a lifeline. In both `Play` methods, throw for a name the model does not have. Refuse a repeated include, extend, association or generalization in the builder.

### RR-uml-dsls-11

- **Where:** `P/package-violation.cs:7`; `P/package-conformance.cs:112-113`.
- **Fix:** add the `ObservedDependency` to `PackageViolation`. Muundo then makes one call and looks up the evidence by edge.

### RR-uml-dsls-12

- **Where:** `P/package-model-builder.cs:54-60`; `P/package-conformance.cs:285-304`; the model is `ARCH/tests/architecture/architecture-conformance-tests/architecture-package-model.cs`.

### RR-uml-dsls-16

- **Fix:** correct the first two. The third is corrected together with RR-uml-dsls-01.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T19 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
