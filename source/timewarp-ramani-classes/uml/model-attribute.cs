#region Purpose
// One attribute of a class in a built class model.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An attribute (UML Property owned by a class).
/// </summary>
public sealed class ModelAttribute
{
  internal ModelAttribute(string name, string typeName, string multiplicity)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
  }

  /// <summary>Gets the attribute name. It is the generated property name.</summary>
  public string Name { get; }

  /// <summary>Gets the type name as written, a model classifier or a C# type such as <c>string</c>.</summary>
  public string TypeName { get; }

  /// <summary>Gets the multiplicity literal. The default is <c>1</c>.</summary>
  public string Multiplicity { get; }
}
