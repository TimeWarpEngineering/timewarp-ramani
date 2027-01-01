#region Purpose
// A separate profile declaration for comparing source and run-time class diagrams.
#endregion
#region Design
// Two tagged class stereotypes require a prefix on each tag. The storage kind is an enum, so
// the diagram must distinguish its member name from the quoted table name.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

public abstract class StorageProfile : Profile
{
  public enum Persistence
  {
    Table,
    View,
  }

  [Extends(Metaclass.Class)]
  public sealed record Entity(string Table) : Stereotype;

  [Extends(Metaclass.Class)]
  public sealed record Storage(Persistence Persistence) : Stereotype;

  [Extends(Metaclass.Enumeration)]
  public sealed record Lookup(int Size) : Stereotype;

  [Extends(Metaclass.Property)]
  public sealed record Owned : Stereotype;

  [Extends(Metaclass.Association)]
  public sealed record Contains : Stereotype;

  [Extends(Metaclass.Generalization)]
  public sealed record Specializes : Stereotype;
}
