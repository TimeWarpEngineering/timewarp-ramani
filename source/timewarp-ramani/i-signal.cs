#region Purpose
// Marker for signal types that trigger transitions in a Ramani state machine.
#endregion
#region Design
// UML 2.5.1 13.3 and 14.2.3.8: a Trigger references an Event; a SignalEvent names a Signal.
// Ramani's first Event kind is the signal: one C# type per signal, usually a sealed record
// whose properties are the signal's attributes. `On<TSignal>()` constrains TSignal to ISignal so
// the generator can match a dispatched instance by type with a switch, without reflection.
// Call, change and time events are later work (parent 060 decision map).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Marks a type as a signal that can trigger transitions in a Ramani state machine.
/// </summary>
/// <example>
/// <code>
/// public sealed record Toggle : ISignal;
/// </code>
/// </example>
#pragma warning disable CA1040 // Marker interface: the generator matches signals by this constraint
public interface ISignal;
#pragma warning restore CA1040
