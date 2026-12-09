#region Purpose
// A UML 2.5.1 Extension (clause 12.3.3.5): the stereotype extends a metaclass.
#endregion
#region Design
// One attribute per extended metaclass. A specific stereotype inherits its general's extensions, so the
// attribute is Inherited. IsRequired is the Extension's isRequired: in a model that applies the profile,
// every element of that metaclass carries this stereotype or a specialization of it (CM014). Only the
// stereotype that declares the attribute requires it, so a specialization does not repeat the demand.
//
// Metaclass:
// Gets the metaclass the stereotype extends.
//
// IsRequired:
// Gets whether every element of the metaclass must carry the stereotype.
#endregion

namespace TimeWarp.Ramani.Classes;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class ExtendsAttribute : Attribute
{
  public ExtendsAttribute(Metaclass metaclass)
  {
    Metaclass = metaclass;
  }

  public Metaclass Metaclass { get; }

  public bool IsRequired { get; init; }
}
