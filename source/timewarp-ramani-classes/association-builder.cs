#region Purpose
// Configure lambda of an association, aggregation or composition: applies stereotypes to it.
#endregion
#region Design
// The association itself is declared by the six-string call. The lambda only adds what has no place in
// that call. Each end has its own configure lambda (AssociationEndBuilder) for its stereotypes and
// navigability.
//
// Apply:
// Applies a stereotype to the association. Pass `new X(...)`: the generator reads the tags from that
// expression.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class AssociationBuilder
{
  private readonly string Owner;
  private readonly List<AppliedStereotype> Stereotypes = [];
  private bool Completed;

  internal AssociationBuilder(string owner)
  {
    Owner = owner;
  }

  public AssociationBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    if (Completed)
    {
      throw new InvalidOperationException($"{Owner} is already complete.");
    }

    Stereotypes.Add(StereotypeReader.Apply(stereotype, Owner));
    return this;
  }

  internal IReadOnlyList<AppliedStereotype> Complete()
  {
    Completed = true;
    return Stereotypes.ToArray();
  }
}
