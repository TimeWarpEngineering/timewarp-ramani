# Class model profiles

`TimeWarp.Ramani.Classes` implements UML 2.5.1 profiles (clause 12.3) for class models. A profile adds stereotypes with tags to classes, attributes, enumerations, associations, association ends and generalizations. A downstream generator can then read those stereotypes from the model, for example to map an aggregate to a database table.

## Declare a profile

A profile is an abstract class that derives `Profile`. `[Profile("Name")]` sets its UML name; without the attribute, the class name is the name. The profile owns its stereotypes: they are the public records nested in it that derive `Stereotype`.

```csharp
public enum Persistence { Table, View }

[Profile("TimeWarpDomain")]
public abstract class DomainProfile : Profile
{
  [Extends(Metaclass.Class)]
  public abstract record Entity(string? Schema = null) : Stereotype;

  public sealed record AggregateRoot(string Table, string? Schema = null, Persistence Persistence = Persistence.Table)
    : Entity(Schema)
  {
    [StereotypeConstraint("HasAttributes")]
    public static bool HasAttributes(ModelClass extendedModelClass) => extendedModelClass.Attributes.Count > 0;
  }

  [Extends(Metaclass.Association)]
  public sealed record Owned : Stereotype;
}
```

- **Tags** are the parameters of the record's primary constructor. A parameter default is the tag default. A parameter without a default is a required tag, and the C# compiler enforces it.
- **Tag values are compile-time constants**: numbers, `bool`, `char`, `string`, enums, and their nullable forms. An array tag has no constant value, and the generator reports it as CM015.
- **Extensions**: `[Extends(Metaclass.X)]` names a metaclass the stereotype extends: `Class`, `Property`, `Association`, `Operation`, `Enumeration` or `Generalization`. A stereotype may extend several metaclasses. `IsRequired = true` is UML `isRequired`: in a model that applies the profile, every element of that metaclass carries the stereotype or a specialization of it.
- **Generalization**: record inheritance. A specific stereotype inherits its general's extensions and constraints. An abstract record is an abstract stereotype and cannot be applied.
- **Constraints**: a public static `bool` method marked `[StereotypeConstraint("Name")]` that takes the extended element (`ModelClass`, `ModelAttribute`, `ModelEnumeration`, `Association`, `AssociationEnd`, `Generalization`, or `IStereotypedElement`). The generator reports CM019 if the method lacks either `public` or `static`. Only `Build()` runs constraints. A constraint that returns false becomes a CM017 warning on `ClassModelDefinition.Diagnostics`. The generator cannot run compiled code, so the model's own `Definition()` test is where a constraint fails.

## Apply a profile and its stereotypes

```csharp
using static DomainProfile;

ClassModel.Named("roles")
  .ApplyProfile<DomainProfile>()
  .Class("Role", static role => role
    .Attribute("Code", "string")
    .Apply(new AggregateRoot("roles", Persistence: Persistence.View)))
  .Class("Grant", static grant => grant.Attribute("Permission", "string"))
  .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", configure: static grants => grants.Apply(new Owned()))
  .Build();
```

- `ApplyProfile<T>()` on the model is the UML ProfileApplication. Apply each profile once: a second `ApplyProfile<T>()` of the same profile throws at run time, and the generator reports it as CM010.
- `.Apply(new X(...))` applies a stereotype to a class, either inside the configure lambda or between `Class("Name")` and `Done()`, or to an enumeration in the same two ways.
- To apply a stereotype to an Association, Aggregation or Composition, use `configure:` as in the example above. This parameter follows the two optional end lambdas. A positional lambda immediately after the six strings configures the first end. Generalization takes its relationship lambda immediately after its two strings. Only `Apply` is allowed in a relationship lambda.
- Attributes and association ends are Properties. `Attribute(name, type[, multiplicity], configure)` and the end lambdas of Association (`end1`, `end2`), Aggregation and Composition (`wholeEnd`, `partEnd`) take `Apply` too. See [Class model properties](class-model-properties.md). An `IsRequired` extension of `Property` applies to every attribute and every association end, navigable or not.
- An element may carry several stereotypes. No builder applies a stereotype to an operation yet. Until then, an `IsRequired` extension of `Operation` reports CM014 on every operation.
- Write `new X(...)` in the call. The generator reads the tags from that expression. A value typed as a general stereotype throws at run time, and the generator reports CM015 for any argument that is not `new X(...)`.

## Read the model

`ClassModelDefinition.ProfileApplications` lists the applied profiles and the extensions their stereotypes declare. Every stereotyped element (`ModelClass`, `ModelAttribute`, `ModelOperation`, `ModelEnumeration`, `Association`, `AssociationEnd`, `Generalization`) implements `IStereotypedElement`:

```csharp
ModelClass role = definition.Classes.Single(static modelClass => modelClass.Name == "Role");
role.Has<Entity>();                       // true: AggregateRoot specializes Entity
role.Stereotype<AggregateRoot>()!.Table;  // "roles"
role.Stereotypes[0].TaggedValues;         // Table = "roles", Schema = null, Persistence = View
```

Each `TaggedValue` has `Name`, `Value` (the argument, or the default when the argument was omitted) and `IsDefault`.

The class-model generator reads the same applications. For each `Apply`, it records the stereotype's type, profile, metaclasses and generals, and one equatable `(Name, TypeName, Value, IsDefault)` per tag. It takes named and positional arguments from the semantic model and takes omitted arguments from `IParameterSymbol.ExplicitDefaultValue`. An enum tag holds its member name. Because the applied stereotypes are equatable, an edit that does not touch the chain leaves the generator's cached model in place.

## Diagram

`RamaniClassDiagram` draws each stereotype on a class or enumeration as `«Name»` above the name. Tags that differ from their defaults go in the tagged-value compartment, one `{name = value}` line each. When two stereotypes on one element both have such tags, each line starts with `«Name» `. Attribute stereotypes are drawn before the attribute line, and a navigable end's stereotypes before its role line. An end's stereotypes also start its relation end label, `«OwnedEnd» Permissions 0..*`. An association or generalization shows its stereotypes as the relation label.

## Diagnostics

| Id | Severity | Where | Rule |
| --- | --- | --- | --- |
| CM013 | Error | `Build()` and generator | The stereotype does not extend the element's metaclass. |
| CM014 | Error | `Build()` and generator | An `isRequired` extension has no application on an element of that metaclass. |
| CM015 | Error | Generator | A tag argument is missing, is not a constant, or has the wrong type. Also reported for an `Apply` argument that is not `new X(...)`, an object initializer, an abstract stereotype, or a tag type that cannot hold a constant. |
| CM016 | Error | `Build()` and generator | The stereotype's profile is not applied to the model, or the record is not nested in a `Profile`. |
| CM017 | Warning | `Build()` only | A `[StereotypeConstraint]` returned false. Constraints run only when the model has no errors. |
| CM019 | Error | Generator | A `[StereotypeConstraint]` method must be `public static`. |

## Out of the first cut

These parts of UML 2.5.1 profiles are not implemented: ProfileApplication `isStrict`, metaclass and metamodel references, stereotypes on stereotype properties, profile nesting and import, and XMI. Constraints are C# predicates, not OCL.
