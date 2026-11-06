#region Purpose
// The values one instance gives one attribute (UML 2.5.1 Slot, clause 9.8).
#endregion
#region Design
// Values is a list because an attribute may be multi-valued. A single null means the slot is
// empty, the same as leaving it out. Each value is a CLR value or an InstanceValue.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A slot: the values an instance gives one attribute (UML 2.5.1 Slot).
/// </summary>
public sealed class Slot
{
  internal Slot(string attributeName, IReadOnlyList<object?> values)
  {
    AttributeName = attributeName;
    Values = values;
  }

  /// <summary>Gets the attribute the slot gives values to (UML definingFeature).</summary>
  public string AttributeName { get; }

  /// <summary>Gets the values, in the order written. A value is a CLR value or an <see cref="InstanceValue"/>.</summary>
  public IReadOnlyList<object?> Values { get; }
}
