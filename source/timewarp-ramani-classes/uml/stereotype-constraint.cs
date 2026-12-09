#region Purpose
// One [StereotypeConstraint] predicate, ready to run against an element.
#endregion
#region Design
// The method's parameter type decides which elements it reads. A stereotype that extends Class and
// Enumeration may have a constraint over ModelClass only; it does not run on an enumeration.
// Exceptions from the predicate are not wrapped in TargetInvocationException.
//
// AppliesTo:
// Gets whether the predicate takes this kind of element.
//
// Holds:
// Runs the predicate on element.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

internal sealed class StereotypeConstraint
{
  private readonly MethodInfo PredicateMethodInfo;
  private readonly Type ElementType;

  internal StereotypeConstraint(string name, MethodInfo predicateMethodInfo)
  {
    Name = name;
    PredicateMethodInfo = predicateMethodInfo;
    ElementType = predicateMethodInfo.GetParameters()[0].ParameterType;
  }

  public string Name { get; }

  public bool AppliesTo(IStereotypedElement stereotypedElement) => ElementType.IsInstanceOfType(stereotypedElement);

  public bool Holds(IStereotypedElement stereotypedElement) =>
    (bool)PredicateMethodInfo.Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, [stereotypedElement], culture: null)!;
}
