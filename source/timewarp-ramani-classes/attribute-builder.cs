#region Purpose
// Configure lambda of an attribute: stereotypes and isDerived.
#endregion
#region Design
// The attribute itself is declared by the name, type and multiplicity strings. The lambda only adds what has
// no place in that call. Complete hands the flag and a copy of the stereotypes to ClassBuilder, and a later
// call throws, so the attribute in the model cannot change.
//
// Apply:
// Applies a stereotype to the attribute (a Property). Pass `new X(...)`: the generator reads the tags from
// that expression.
//
// Derived:
// Marks the attribute derived (UML 2.5.1 isDerived). Its value is computed by hand-written code.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class AttributeBuilder
{
  private readonly StereotypeApplications StereotypeApplications;
  private bool IsDerived;

  internal AttributeBuilder(string owner)
  {
    StereotypeApplications = new(owner);
  }

  public AttributeBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    StereotypeApplications.Apply(stereotype);
    return this;
  }

  public AttributeBuilder Derived()
  {
    StereotypeApplications.RequireOpen();
    IsDerived = true;
    return this;
  }

  internal (bool IsDerived, IReadOnlyList<AppliedStereotype> Stereotypes) Complete()
  {
    return (IsDerived, StereotypeApplications.Complete());
  }
}
