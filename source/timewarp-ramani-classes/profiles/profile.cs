#region Purpose
// Base class of a UML 2.5.1 profile (clause 12.3): the package that owns a set of stereotypes.
#endregion
#region Design
// A profile is a C# class that derives Profile. Its stereotypes are the public records nested in it that
// derive Stereotype. Nesting is how a profile owns its stereotypes, so ApplyProfile and the generator can
// list them (an isRequired extension needs that list) without scanning assemblies.
// The class is never instantiated. Mark it abstract. ProfileAttribute names it; without the attribute the
// class name is the profile name.
// Out of the first cut: ProfileApplication isStrict, metaclass and metamodel references, profile nesting
// and profile import.
#endregion

namespace TimeWarp.Ramani.Classes;

public abstract class Profile
{
  protected Profile()
  {
  }
}
