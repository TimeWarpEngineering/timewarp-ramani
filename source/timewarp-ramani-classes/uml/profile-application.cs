#region Purpose
// A ProfileApplication (UML 2.5.1 12.3.3.6): the model applies a profile, so its stereotypes may be used.
#endregion
#region Design
// isStrict is out of the first cut: it filters which metaclasses a tool shows and changes no rule here.
//
// ProfileName:
// Gets the name from ProfileAttribute, or the class name.
//
// ProfileType:
// Gets the profile class.
//
// Extensions:
// Gets the extensions the profile's stereotypes declare, in declaration order.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ProfileApplication
{
  internal ProfileApplication(string profileName, Type profileType, IReadOnlyList<Extension> extensions)
  {
    ProfileName = profileName;
    ProfileType = profileType;
    Extensions = extensions;
  }

  public string ProfileName { get; }

  public Type ProfileType { get; }

  public IReadOnlyList<Extension> Extensions { get; }
}
