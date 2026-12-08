#region Purpose
// One attribute of a class in a built class model.
#endregion

#region Design
// Name:
// Gets the attribute name. It is the generated property name.
//
// TypeName:
// Gets the type name as written, a model classifier or a C# type such as `string`.
//
// Multiplicity:
// Gets the multiplicity literal. The default is `1`.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelAttribute
{
  internal ModelAttribute(string name, string typeName, string multiplicity)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
  }

  public string Name { get; }

  public string TypeName { get; }

  public string Multiplicity { get; }
}
