#region Purpose
// One Extension a profile owns: a stereotype extends a metaclass (UML 2.5.1 12.3.3.5).
#endregion
#region Design
// Read from the ExtendsAttribute a stereotype declares itself, not the ones it inherits, so a required
// extension is listed once, on the stereotype that requires it.
//
// StereotypeName:
// Gets the stereotype's record name.
//
// StereotypeType:
// Gets the stereotype record type. A specialization of it satisfies a required extension.
//
// Metaclass:
// Gets the extended metaclass.
//
// IsRequired:
// Gets whether every element of the metaclass must carry the stereotype.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class Extension
{
  internal Extension(string stereotypeName, Type stereotypeType, Metaclass metaclass, bool isRequired)
  {
    StereotypeName = stereotypeName;
    StereotypeType = stereotypeType;
    Metaclass = metaclass;
    IsRequired = isRequired;
  }

  public string StereotypeName { get; }

  public Type StereotypeType { get; }

  public Metaclass Metaclass { get; }

  public bool IsRequired { get; }
}
