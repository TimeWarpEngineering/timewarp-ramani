#region Purpose
// Apply the profile declared by the door contracts.
#endregion

using TimeWarp.Ramani.Classes;

namespace Door;

internal static class StoredDoor
{
  public static object Definition() =>
    ClassModel.Named("stored-door")
      .ApplyProfile<Contracts.StorageProfile>()
      .Class("Door", static door => door.Apply(new Contracts.StorageProfile.Stored(42)))
      .Build();
}
