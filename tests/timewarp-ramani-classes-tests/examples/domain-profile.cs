#region Purpose
// A small domain profile for the profile tests: the shape task 580 sketched for the TimeWarp domain.
#endregion
#region Design
// Entity is abstract and generalizes AggregateRoot, so «AggregateRoot» satisfies a demand for «Entity».
// AggregateRoot has a required tag (Table), two optional tags and an enum tag, and one constraint over the
// UML model types. Column extends Property and ValueObject extends Class; Owned extends Association,
// Lookup extends Enumeration with a required tag, and Specializes extends Generalization.
// StrictProfile has an isRequired extension: every class in a model that applies it is a «Kind».
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;

namespace TimeWarp.Ramani.Classes.Examples.Profiles;

public enum Persistence
{
  Table,

  View,
}

[Profile("TimeWarpDomain")]
public abstract class DomainProfile : Profile
{
  [Extends(Metaclass.Class)]
  public abstract record Entity(string? Schema = null) : Stereotype;

  public sealed record AggregateRoot(string Table, string? Schema = null, bool Audited = false, Persistence Persistence = Persistence.Table) : Entity(Schema)
  {
    [StereotypeConstraint("HasAttributes")]
    public static bool HasAttributes(ModelClass extendedModelClass) => extendedModelClass.Attributes.Count > 0;
  }

  [Extends(Metaclass.Class)]
  public sealed record ValueObject : Stereotype;

  [Extends(Metaclass.Property)]
  public sealed record Column(int MaxLength = 0) : Stereotype;

  [Extends(Metaclass.Association)]
  public sealed record Owned(string? Table = null) : Stereotype;

  [Extends(Metaclass.Enumeration)]
  public sealed record Lookup(int Size) : Stereotype;

  [Extends(Metaclass.Generalization)]
  public sealed record Specializes : Stereotype;
}

[Profile]
public abstract class StrictProfile : Profile
{
  [Extends(Metaclass.Class, IsRequired = true)]
  public abstract record Kind : Stereotype;

  public sealed record Thing : Kind;
}
