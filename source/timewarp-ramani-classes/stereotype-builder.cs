#region Purpose
// Applies stereotypes to an association or generalization.
#endregion
#region Design
// Pass a new stereotype expression to Apply so the generator can read its tags.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class StereotypeBuilder
{
  private readonly StereotypeApplications StereotypeApplications;

  internal StereotypeBuilder(string owner)
  {
    StereotypeApplications = new(owner);
  }

  public StereotypeBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    StereotypeApplications.Apply(stereotype);
    return this;
  }

  internal IReadOnlyList<AppliedStereotype> Complete() => StereotypeApplications.Complete();
}
