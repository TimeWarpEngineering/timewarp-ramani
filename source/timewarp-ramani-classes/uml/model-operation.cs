#region Purpose
// One operation of a class in a built class model: its signature and its contract.
#endregion
#region Design
// A null ReturnTypeName is a void operation. The generator emits a public method with this signature
// and a private partial NameCore the author implements. IsGuarded makes that method evaluate the
// preconditions before NameCore and the postconditions after it (task 004 Notes).
//
// Name:
// Gets the operation name. It is the generated method name.
//
// Parameters:
// Gets the parameters, in declaration order.
//
// ReturnTypeName:
// Gets the return type name, or null when the operation returns nothing.
//
// ReturnMultiplicity:
// Gets the multiplicity literal of the return value. The default is `1`.
//
// Preconditions:
// Gets the preconditions, in declaration order.
//
// Postconditions:
// Gets the postconditions, in declaration order.
//
// IsGuarded:
// Gets whether the generated method evaluates the conditions and throws on a violation.
//
// IsUntyped:
// Gets whether the operation was declared with ClassBuilder.Operation(name, configure), which names no
// record. Such an operation has no conditions and is not guarded. It is legal only on a model whose records
// are off (CM018), because Ramani's emitter writes operations only on the records it generates.
//
// IsConstrained:
// Gets whether the operation has at least one precondition or postcondition.
//
// Metaclass:
// Gets Metaclass.Operation.
//
// Stereotypes:
// Gets the applied stereotypes. Always empty: no builder applies a stereotype to an operation yet, so a
// required Operation extension reports CM014 on each operation.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelOperation : IStereotypedElement
{
  internal ModelOperation
  (
    string name,
    IReadOnlyList<OperationParameter> parameters,
    string? returnTypeName,
    string returnMultiplicity,
    IReadOnlyList<OperationCondition> preconditions,
    IReadOnlyList<OperationCondition> postconditions,
    bool isGuarded,
    bool isUntyped
  )
  {
    Name = name;
    Parameters = parameters;
    ReturnTypeName = returnTypeName;
    ReturnMultiplicity = returnMultiplicity;
    Preconditions = preconditions;
    Postconditions = postconditions;
    IsGuarded = isGuarded;
    IsUntyped = isUntyped;
  }

  public string Name { get; }

  public IReadOnlyList<OperationParameter> Parameters { get; }

  public string? ReturnTypeName { get; }

  public string ReturnMultiplicity { get; }

  public IReadOnlyList<OperationCondition> Preconditions { get; }

  public IReadOnlyList<OperationCondition> Postconditions { get; }

  public bool IsGuarded { get; }

  public bool IsUntyped { get; }

  public bool IsConstrained => Preconditions.Count > 0 || Postconditions.Count > 0;

  public Metaclass Metaclass => Metaclass.Operation;

  public IReadOnlyList<AppliedStereotype> Stereotypes => [];
}
