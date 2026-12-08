#region Purpose
// One enumeration in a built class model.
#endregion

#region Design
// Literals:
// Gets the literal names, in declaration order.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelEnumeration
{
  internal ModelEnumeration(string name, IReadOnlyList<string> literals)
  {
    Name = name;
    Literals = literals;
  }

  public string Name { get; }

  public IReadOnlyList<string> Literals { get; }
}
