#region Purpose
// One stereotype applied to one model element, with its tagged values.
#endregion
#region Design
// Built by Apply from the record instance. The record is kept, so a downstream reader can pattern match
// on it; the tagged values are the same data by name.
// Metaclasses are the extensions the record declares and inherits. ProfileType is the class the record is
// nested in, or null when it is not nested in a Profile (CM016).
//
// Name:
// Gets the stereotype's record name, as «Name» shows it.
//
// StereotypeType:
// Gets the stereotype record type.
//
// ProfileType:
// Gets the profile class that owns the stereotype, or null.
//
// Stereotype:
// Gets the applied record.
//
// Metaclasses:
// Gets the metaclasses the stereotype extends, its general's included.
//
// TaggedValues:
// Gets one value per primary-constructor parameter, in parameter order.
//
// Is:
// Gets whether the stereotype is stereotypeType or a specialization of it.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class AppliedStereotype
{
  internal AppliedStereotype
  (
    Stereotype stereotype,
    Type? profileType,
    IReadOnlyList<Metaclass> metaclasses,
    IReadOnlyList<TaggedValue> taggedValues,
    IReadOnlyList<StereotypeConstraint> constraints
  )
  {
    Stereotype = stereotype;
    StereotypeType = stereotype.GetType();
    Name = StereotypeType.Name;
    ProfileType = profileType;
    Metaclasses = metaclasses;
    TaggedValues = taggedValues;
    Constraints = constraints;
  }

  public string Name { get; }

  public Type StereotypeType { get; }

  public Type? ProfileType { get; }

  public Stereotype Stereotype { get; }

  public IReadOnlyList<Metaclass> Metaclasses { get; }

  public IReadOnlyList<TaggedValue> TaggedValues { get; }

  internal IReadOnlyList<StereotypeConstraint> Constraints { get; }

  public bool Is(Type stereotypeType)
  {
    ArgumentNullException.ThrowIfNull(stereotypeType);
    return StereotypeType.IsAssignableTo(stereotypeType);
  }
}
