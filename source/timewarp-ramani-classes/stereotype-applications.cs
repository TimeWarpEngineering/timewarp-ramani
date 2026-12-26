#region Purpose
// Keeps a builder's stereotype applications and guards against changes after completion.
#endregion
#region Design
// Complete returns a snapshot. Other builder mutations use the same RequireOpen check as Apply.
#endregion

namespace TimeWarp.Ramani.Classes;

internal sealed class StereotypeApplications
{
  private readonly string Owner;
  private readonly List<AppliedStereotype> Stereotypes = [];
  private bool Completed;

  public StereotypeApplications(string owner)
  {
    Owner = owner;
  }

  public void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"{Owner} is already complete.");
    }
  }

  public void Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    RequireOpen();
    Stereotypes.Add(StereotypeReader.Apply(stereotype, Owner));
  }

  public IReadOnlyList<AppliedStereotype> Complete()
  {
    RequireOpen();
    Completed = true;
    return Stereotypes.ToArray();
  }
}
