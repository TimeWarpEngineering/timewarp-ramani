#region Purpose
// Configure lambda of a generalization: applies stereotypes to it.
#endregion
#region Design
// The generalization itself is declared by the two-string call. The lambda only adds what has no place in
// that call.
//
// Apply:
// Applies a stereotype to the generalization. Pass `new X(...)`: the generator reads the tags from that
// expression.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class GeneralizationBuilder
{
  private readonly string Owner;
  private readonly List<AppliedStereotype> Stereotypes = [];
  private bool Completed;

  internal GeneralizationBuilder(string owner)
  {
    Owner = owner;
  }

  public GeneralizationBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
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
