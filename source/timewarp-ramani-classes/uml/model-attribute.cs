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
//
// Metaclass:
// Gets Metaclass.Property.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called. Empty until attributes take a configure
// lambda.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelAttribute : IStereotypedElement
{
  internal ModelAttribute(string name, string typeName, string multiplicity, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
    Stereotypes = stereotypes;
  }

  public string Name { get; }

  public string TypeName { get; }

  public string Multiplicity { get; }

  public Metaclass Metaclass => Metaclass.Property;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
