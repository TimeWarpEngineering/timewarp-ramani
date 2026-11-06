#region Purpose
// One parameter of an operation in a built class model.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An operation parameter (UML 2.5.1 Parameter with direction in).
/// </summary>
public sealed class OperationParameter
{
  internal OperationParameter(string name, string typeName, string multiplicity)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
  }

  /// <summary>Gets the parameter name. It is the generated C# parameter name.</summary>
  public string Name { get; }

  /// <summary>Gets the type name as written, a model classifier or a C# type such as <c>decimal</c>.</summary>
  public string TypeName { get; }

  /// <summary>Gets the multiplicity literal. The default is <c>1</c>.</summary>
  public string Multiplicity { get; }
}
