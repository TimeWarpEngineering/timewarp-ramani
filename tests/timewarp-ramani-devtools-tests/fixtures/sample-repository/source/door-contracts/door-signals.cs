#region Purpose
// The door machine's states and signals.
#endregion

#region Design
// Plain types in another file: the provider reads door-machine.cs alone, so it stubs these names from syntax.
#endregion

namespace Door;

public enum DoorState
{
  Closed,
  Opened,
  Locked,
}

public sealed record OpenDoor;

public sealed record CloseDoor;

public sealed record LockDoor;

public sealed record UnlockDoor;
