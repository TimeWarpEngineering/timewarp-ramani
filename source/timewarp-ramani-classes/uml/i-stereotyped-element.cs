#region Purpose
// A model element a stereotype can be applied to.
#endregion
#region Design
// ModelClass, ModelAttribute, ModelOperation, ModelEnumeration, Association, AssociationEnd and
// Generalization implement it. Has and
// Stereotype on StereotypedElements read it by record type, so a constraint can write
// `attribute.Has<Id>()`.
//
// Metaclass:
// Gets the UML metaclass of the element.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public interface IStereotypedElement
{
  Metaclass Metaclass { get; }

  IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
