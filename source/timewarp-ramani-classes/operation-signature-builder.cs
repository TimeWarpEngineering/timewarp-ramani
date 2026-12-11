#region Purpose
// Configure lambda of an untyped operation: parameters and a return type, and nothing that needs a record.
#endregion
#region Design
// ClassBuilder.Operation(name, configure) hands this builder to the lambda. It has no type argument, so
// it has no Pre, Post or Guarded: a condition is a lambda over the generated record, and an untyped
// operation is for a model whose records are off, where Ramani generates no record. That a condition
// does not compile here is the point. The operation is marked ModelOperation.IsUntyped, and a records-on
// model with one is CM018.
// Only the lambda form exists. The operation completes when the lambda returns.
// Names that are not C# identifiers throw here, like OperationBuilder{T}. Types and multiplicities are
// the attribute vocabulary and are checked at Build (CM009, CM001). TypeName is kept as written.
//
// Parameter:
// Adds a parameter.
//
// Returns:
// Declares the return type. An operation without one returns nothing.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class OperationSignatureBuilder
{
  private readonly string Owner;
  private readonly List<OperationParameter> Parameters = [];
  private string? ReturnTypeName;
  private string ReturnMultiplicity = "1";
  private bool Completed;

  internal OperationSignatureBuilder(string owner)
  {
    Owner = owner;
  }

  public OperationSignatureBuilder Parameter(string name, string typeName, string multiplicity = "1")
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    if (!CSharpNames.IsIdentifier(name))
    {
      throw new InvalidOperationException($"Operation '{Owner}': parameter '{name}' is not a C# identifier.");
    }

    Parameters.Add(new OperationParameter(name, typeName, multiplicity));
    return this;
  }

  public OperationSignatureBuilder Returns(string typeName, string multiplicity = "1")
  {
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    if (ReturnTypeName is not null)
    {
      throw new InvalidOperationException($"Operation '{Owner}' already returns '{ReturnTypeName}'.");
    }

    ReturnTypeName = typeName;
    ReturnMultiplicity = multiplicity;
    return this;
  }

  internal ModelOperation Complete(string name)
  {
    RequireOpen();
    Completed = true;
    return new ModelOperation(name, Parameters.ToArray(), ReturnTypeName, ReturnMultiplicity, [], [], isGuarded: false, isUntyped: true);
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Operation '{Owner}' is already complete.");
    }
  }
}
