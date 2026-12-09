#region Purpose
// Typed reads of the stereotypes applied to an element.
#endregion
#region Design
// Has:
// Gets whether the element carries TStereotype or a specialization of it.
//
// Stereotype:
// Gets the first applied TStereotype (or specialization), or null.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public static class StereotypedElements
{
  public static bool Has<TStereotype>(this IStereotypedElement stereotypedElement) where TStereotype : Stereotype =>
    stereotypedElement.Stereotype<TStereotype>() is not null;

  public static TStereotype? Stereotype<TStereotype>(this IStereotypedElement stereotypedElement) where TStereotype : Stereotype
  {
    ArgumentNullException.ThrowIfNull(stereotypedElement);
    foreach (AppliedStereotype appliedStereotype in stereotypedElement.Stereotypes)
    {
      if (appliedStereotype.Stereotype is TStereotype stereotype)
      {
        return stereotype;
      }
    }

    return null;
  }
}
