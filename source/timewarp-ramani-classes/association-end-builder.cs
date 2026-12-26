#region Purpose
// Configure lambda of one association end: stereotypes and navigability.
#endregion
#region Design
// The end itself is declared by its (type, role, multiplicity) strings in the Association, Aggregation or
// Composition call. An end is navigable unless NonNavigable is called. Complete hands the flag and a copy
// of the stereotypes to ClassModelBuilder, and a later call throws.
//
// Apply:
// Applies a stereotype to the end (a Property). Pass `new X(...)`: the generator reads the tags from that
// expression.
//
// NonNavigable:
// Makes the end owned by the association (UML 2.5.1 11.5.3.1), so its type has no property for the role.
// A composition part that must not point back at its whole uses it on the part end.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class AssociationEndBuilder
{
  private readonly StereotypeApplications StereotypeApplications;
  private bool IsNavigable = true;

  internal AssociationEndBuilder(string owner)
  {
    StereotypeApplications = new(owner);
  }

  public AssociationEndBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    StereotypeApplications.Apply(stereotype);
    return this;
  }

  public AssociationEndBuilder NonNavigable()
  {
    StereotypeApplications.RequireOpen();
    IsNavigable = false;
    return this;
  }

  internal (bool IsNavigable, IReadOnlyList<AppliedStereotype> Stereotypes) Complete()
  {
    return (IsNavigable, StereotypeApplications.Complete());
  }
}
