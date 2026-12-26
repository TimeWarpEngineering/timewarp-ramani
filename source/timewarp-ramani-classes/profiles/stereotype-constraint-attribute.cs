#region Purpose
// Marks a static predicate on a stereotype as one of its constraints.
#endregion
#region Design
// The method is public static, returns bool and takes the extended element: ModelClass, ModelAttribute,
// ModelEnumeration, Association, AssociationEnd, Generalization or ModelOperation. A constraint on
// IStereotypedElement accepts any of them. It reads the
// UML model types, which exist before the model, so it is compiled C#, not an expression string.
// ClassModelBuilder.Build runs it on each element the stereotype is applied to and records a false result
// as a CM017 warning. The generator cannot run it, so the model's Definition() test is where it fails.
// A method with another signature is a definition error, thrown when the stereotype is applied.
//
// Name:
// Gets the constraint name a CM017 warning reports.
#endregion

namespace TimeWarp.Ramani.Classes;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class StereotypeConstraintAttribute : Attribute
{
  public StereotypeConstraintAttribute(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    Name = name;
  }

  public string Name { get; }
}
