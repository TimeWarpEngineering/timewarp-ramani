#region Purpose
// One enumeration in a built class model.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An enumeration (UML 2.5.1 Enumeration).
/// </summary>
public sealed class ModelEnumeration
{
  internal ModelEnumeration(string name, IReadOnlyList<string> literals)
  {
    Name = name;
    Literals = literals;
  }

  /// <summary>Gets the enumeration name.</summary>
  public string Name { get; }

  /// <summary>Gets the literal names, in declaration order.</summary>
  public IReadOnlyList<string> Literals { get; }
}
