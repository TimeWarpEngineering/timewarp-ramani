#region Purpose
// Task 008 sample machine: a door that refuses what it cannot do, proven exhaustive at compile time.
#endregion
#region Design
// `.Exhaustive()` makes every undecided (state, signal) pair a compile-time error (SM027), and
// `.Signals<...>()` declares the universe, so KnockDoor, which only Closed mentions, is still checked
// in every state. Closed names each refusal on its own line (`.Refuse<T>(reason)`); Opened and Locked
// use `.RefuseOthers(...)`, the `default:` arm that decides every remaining pair with one reason (the
// generator notes with SM029 that this hides a pair forgotten there). A signal outside the universe
// (the host's Doorbell) is still Ignored: UML discards it (14.2.3.9.1) and SignalIgnored reports it.
#endregion

namespace RamaniAotHost;

public enum DoorState
{
  Closed,
  Opened,
  Locked,
}

public sealed record OpenDoor : ISignal;

public sealed record CloseDoor : ISignal;

public sealed record LockDoor : ISignal;

public sealed record UnlockDoor : ISignal;

public sealed record KnockDoor : ISignal;

public sealed class DoorLog
{
  public List<string> Entries { get; } = [];
}

public sealed partial class DoorMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DoorState, DoorLog>("door")
      .Exhaustive()
      .Signals<OpenDoor, CloseDoor, LockDoor, UnlockDoor, KnockDoor>()
      .Initial(DoorState.Closed)
      .State(DoorState.Closed)
        .On<OpenDoor>().GoTo(DoorState.Opened).Done()
        .On<LockDoor>().GoTo(DoorState.Locked).Done()
        .Refuse<CloseDoor>("the door is already closed")
        .Refuse<UnlockDoor>("the door is not locked")
        .Refuse<KnockDoor>("nobody is home")
        .Done()
      .State(DoorState.Opened)
        .On<CloseDoor>().GoTo(DoorState.Closed).Done()
        .RefuseOthers(static (_, signal) => $"the door is open; {signal.GetType().Name} needs it closed")
        .Done()
      .State(DoorState.Locked)
        .On<UnlockDoor>().GoTo(DoorState.Closed).Done()
        .RefuseOthers(static (_, _) => "the door is locked")
        .Done()
      .Build();
}
