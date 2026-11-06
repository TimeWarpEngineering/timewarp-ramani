#region Purpose
// One operation of a class in a built class model: its signature and its contract.
#endregion
#region Design
// A null ReturnTypeName is a void operation. The generator emits a public method with this signature
// and a private partial NameCore the author implements. IsGuarded makes that method evaluate the
// preconditions before NameCore and the postconditions after it (task 004 Notes).
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An operation (UML 2.5.1 Operation, clause 9.6) with its preconditions and postconditions.
/// </summary>
public sealed class ModelOperation
{
  internal ModelOperation
  (
    string name,
    IReadOnlyList<OperationParameter> parameters,
    string? returnTypeName,
    string returnMultiplicity,
    IReadOnlyList<OperationCondition> preconditions,
    IReadOnlyList<OperationCondition> postconditions,
    bool isGuarded
  )
  {
    Name = name;
    Parameters = parameters;
    ReturnTypeName = returnTypeName;
    ReturnMultiplicity = returnMultiplicity;
    Preconditions = preconditions;
    Postconditions = postconditions;
    IsGuarded = isGuarded;
  }

  /// <summary>Gets the operation name. It is the generated method name.</summary>
  public string Name { get; }

  /// <summary>Gets the parameters, in declaration order.</summary>
  public IReadOnlyList<OperationParameter> Parameters { get; }

  /// <summary>Gets the return type name, or null when the operation returns nothing.</summary>
  public string? ReturnTypeName { get; }

  /// <summary>Gets the multiplicity literal of the return value. The default is <c>1</c>.</summary>
  public string ReturnMultiplicity { get; }

  /// <summary>Gets the preconditions, in declaration order.</summary>
  public IReadOnlyList<OperationCondition> Preconditions { get; }

  /// <summary>Gets the postconditions, in declaration order.</summary>
  public IReadOnlyList<OperationCondition> Postconditions { get; }

  /// <summary>Gets whether the generated method evaluates the conditions and throws on a violation.</summary>
  public bool IsGuarded { get; }

  /// <summary>Gets whether the operation has at least one precondition or postcondition.</summary>
  public bool IsConstrained => Preconditions.Count > 0 || Postconditions.Count > 0;
}
