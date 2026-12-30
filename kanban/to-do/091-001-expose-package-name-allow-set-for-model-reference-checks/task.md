# Expose package-name allow-set for model reference checks

Lands-with: 091

## Description

`TimeWarp.Ramani.Model` (task 091-002) must judge a cross-package structural reference with the allow-set `PackageConformance` already implements. `IsAllowed` is private and `AllowedTargets` is `internal`. `Check` takes observed bound names and lists an unbound name as unclaimed, so it is the wrong entry point for two UML package names.

Add a public wrapper, `PackageConformance.AllowsReference(PackageModelDefinition, string fromPackage, string toPackage)`, that uses that one allow-set. Do not copy the rule into a second loop, and do not grant `InternalsVisibleTo` to the model assembly.

The contract is `documentation/unified-model.md`, section "Structural edges". This is the first implementation child of 091.

## Checklist

- [ ] Add `AllowsReference` as a wrapper over the existing allow-set (own `Depends` / `Import` / `Merge`, inherited allow when the package declares no `Depends`, `IsolateChildren` / PK012 unchanged, not transitive through a supplier)
- [ ] Same package name returns true. Differing names return false when either package is absent. Null or empty names throw
- [ ] Tests cover a direct `Depends`, a missing edge, an inherited allow, a supplier that is not transitive, and an isolated boundary
- [ ] `PackageConformance.Check` and its observed-edge results stay as they are

## Notes

- Out of scope: the model package, Roslyn, and DevTools. Those are 091-002, 091-003, and 091-004.
- `ganda kanban depend` lands a kitchen. The parent records ordering in the later children's `Depends on` lists. Leave `Lands-with: 091` in place.
