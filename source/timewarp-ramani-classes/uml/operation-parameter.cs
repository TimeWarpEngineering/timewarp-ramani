#region Purpose
// One parameter of an operation in a built class model.
#endregion

#region Design
// Name:
// Gets the parameter name. It is the generated C# parameter name.
//
// TypeName:
// Gets the type name as written, a model classifier or a C# type such as `decimal`.
//
// Multiplicity:
// Gets the multiplicity literal. The default is `1`.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class OperationParameter
{
  internal OperationParameter(string name, string typeName, string multiplicity)
  {
    Name = name;
    TypeName = typeName;
    Multiplicity = multiplicity;
  }

  public string Name { get; }

  public string TypeName { get; }

  public string Multiplicity { get; }
}
