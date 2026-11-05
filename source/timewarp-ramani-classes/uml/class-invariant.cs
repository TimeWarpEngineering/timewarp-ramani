#region Purpose
// A named constraint that every instance of a class must satisfy.
#endregion
#region Design
// The predicate is a C# boolean expression, not a delegate. The generated record is the type the
// expression reads, and that record is emitted from this model, so the expression cannot name it
// as a compiled lambda in the same compilation. The generator pastes the expression into the record.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A class invariant (UML Constraint owned by a class).
/// </summary>
public sealed class ClassInvariant
{
  internal ClassInvariant(string name, string predicate)
  {
    Name = name;
    Predicate = predicate;
  }

  /// <summary>Gets the invariant name.</summary>
  public string Name { get; }

  /// <summary>Gets the C# boolean expression evaluated against the generated record.</summary>
  public string Predicate { get; }
}
