#region Purpose
// The positional tag gets its name from this declaration in a separate file.
#endregion

using TimeWarp.Ramani.Classes;

namespace Door.Contracts;

internal abstract class StorageProfile : Profile
{
  [Extends(Metaclass.Class)]
  public sealed record Stored(int Capacity, bool Archived = false) : Stereotype;
}
