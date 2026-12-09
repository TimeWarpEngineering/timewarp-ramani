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
// IsDerived:
// Gets whether the attribute is derived (UML 2.5.1 isDerived, drawn `/Name`). Its value is computed, so the
// generator emits a partial get-only property for hand-written code to implement, Materialize does not set
// it, and an instance specification gives it no slot.
//
// Metaclass:
// Gets Metaclass.Property.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called in the attribute's configure lambda.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelAttribute : IStereotypedElement
{
  internal ModelAttribute(string name, string typeName, string multiplicity, bool isDerived, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
    IsDerived = isDerived;
    Stereotypes = stereotypes;
  }

  public string Name { get; }

  public string TypeName { get; }

  public string Multiplicity { get; }

  public bool IsDerived { get; }

  public Metaclass Metaclass => Metaclass.Property;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
