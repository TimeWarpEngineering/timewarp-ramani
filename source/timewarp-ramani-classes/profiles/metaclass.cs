#region Purpose
// The UML 2.5.1 metaclasses a Ramani stereotype may extend (clause 12.3.3.5, Extension).
#endregion
#region Design
// Only the metaclasses a class model has. Property covers attributes now and association ends once those
// take a configure lambda. Operation is here so a profile can declare it; no builder applies a stereotype
// to an operation yet.
//
// Class:
// A class, abstract or concrete.
//
// Property:
// An attribute or an association end.
//
// Association:
// An association, aggregation or composition.
//
// Operation:
// An operation of a class.
//
// Enumeration:
// An enumeration.
//
// Generalization:
// A generalization between two classes.
#endregion

namespace TimeWarp.Ramani.Classes;

public enum Metaclass
{
  Class,

  Property,

  Association,

  Operation,

  Enumeration,

  Generalization,
}
