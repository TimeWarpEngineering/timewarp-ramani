# Class model properties: derived attributes and navigability

In UML 2.5.1 an attribute and an association end are both a Property. `TimeWarp.Ramani.Classes` gives each one a configure lambda. The lambda applies stereotypes (see [Class model profiles](class-model-profiles.md)), marks an attribute derived, or makes an end non-navigable.

```csharp
using static GrantsProfile;

ClassModel.Named("grants")
  .ApplyProfile<GrantsProfile>()
  .Class("Role", static role => role
    .Attribute("Name", "string", static name => name.Apply(new Column(MaxLength: 64)))
    .Attribute("IsProductRole", "bool", static flag => flag.Derived())
    .Attribute("Aliases", "string", "0..*", static aliases => aliases.Apply(new Column())))
  .Class("PermissionGrant", static grant => grant
    .Attribute("PermissionId", "string"))
  .Composition
  (
    "Role", "Permissions", "0..*",
    "PermissionGrant", "Role", "1",
    wholeEnd: static end => end.Apply(new OwnedEnd(Table: "role_permissions")),
    partEnd: static end => end.NonNavigable()
  )
  .Build();
```

## Attributes

`Attribute(name, type, configure)` and `Attribute(name, type, multiplicity, configure)` take an `AttributeBuilder`:

- `Apply(new X(...))` applies a stereotype that extends `Metaclass.Property`.
- `Derived()` makes the attribute derived (UML `isDerived`). Its value is computed, not stored.

`ModelAttribute.IsDerived` and `ModelAttribute.Stereotypes` carry the result.

The generator emits a derived attribute as a partial get-only property. You write its body in a hand-written partial of the generated record:

```csharp
// generated
public sealed partial record Role : IModelRecord<Role>
{
  public required string Name { get; init; }
  public partial bool IsProductRole { get; }
  ...
}

// hand-written
public partial record Role
{
  public partial bool IsProductRole => Name.StartsWith("product.", StringComparison.Ordinal);
}
```

A derived attribute with no body is a compile error. `Materialize` does not set a derived attribute. In an object model, a derived attribute takes no slot: a missing slot is not OM005, and a slot on it is OM003.

## Association ends

`Association` takes `end1` and `end2`, and `Aggregation` and `Composition` take `wholeEnd` and `partEnd`. Each one is an optional `AssociationEndBuilder` lambda that comes after the six strings. The association's own configure lambda comes after the end lambdas. Name the arguments when you skip one: `partEnd: static end => end.NonNavigable()`.

- `Apply(new X(...))` applies a stereotype that extends `Metaclass.Property` to the end.
- `NonNavigable()` makes the end owned by the association, not by its type (UML 2.5.1 §11.5.3.1).

Each end triple is (owning type, role, multiplicity). The role is the property on the owning type. A non-navigable end gives the owning type no property, so the generated record has none and `Materialize` reads none. That is how a composition part avoids a back-reference to its whole: in the example, `PermissionGrant` has no `Role` property. It also needs no back-reference shell when an object model is materialized.

`AssociationEnd.IsNavigable` and `AssociationEnd.Stereotypes` carry the result. `AssociationEnd` is an `IStereotypedElement` with `Metaclass.Property`.

A non-navigable end is still an end:

- Its role still names it. The role counts toward CM007 member names on its type, and a link in an object model may name it.
- Its multiplicity still holds. OM007 and the composite-owner rule OM008 check it.
- A precondition or postcondition cannot read it. The generator reports CM012 and says that the end is non-navigable.

## Diagram

`RamaniClassDiagram` draws:

- A derived attribute as `/Name : Type [m]`.
- A navigable end's role in its type's attribute compartment, with the end's stereotypes before the line. A non-navigable end has no compartment line.
- Each relation end label with the end's stereotypes first: `«OwnedEnd» Permissions 0..*`.
- An open arrowhead toward the navigable side when exactly one end is navigable. With both ends navigable, or neither, no arrowheads are drawn. A composition or aggregation keeps its diamond at the whole, so when only the part's role is navigable it shows no arrowhead.
