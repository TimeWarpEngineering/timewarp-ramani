# Navigability, isDerived, and configure lambdas on attributes and association ends

## Description

Add three UML features Ramani lacks that the Role pilot needs (architecture task 580, gaps G1 to
G3).

Source: timewarp-architecture task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

- **G1 navigability.** A non-navigable association end (owned by the association, UML 2.5.1
  §11.5.3.1). A composition part such as `PermissionGrant` must not get a back-reference to
  `Role`. This answers Ramani task 001's open question about required back-reference "shells".
- **G2 `isDerived`.** A derived property, drawn `/Name` (Role's `IsProductRole`).
- **G3 configure lambdas.** `Attribute(..., configure)` and a configure lambda on association
  ends, so `.Apply(...)` (profiles task) can reach Property.

## Checklist

- [ ] Non-navigable association end in the DSL, interpreter, emitter and Pele
- [ ] `isDerived` on Property in the DSL, emitter and Pele (`/` prefix)
- [ ] Configure lambdas on attributes and association ends; `.Apply` on Property
- [ ] Tests and docs

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)

## Depends on

- 042
