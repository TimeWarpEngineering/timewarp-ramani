#region Purpose
// UML 2.5.1 Trigger metaclass, restricted to signal events.
#endregion
#region Design
// 14.2.3.8: a Transition owns Triggers, each specifying an Event. In 2.5.1 a Trigger references an
// Event (not the UML 2.0 SignalTrigger of the parent draft's metamodel). Ramani's only Event kind
// is a SignalEvent, so a Trigger carries the signal's CLR type directly; an Event type is added
// when a second event kind (time, change) needs it. Name is the signal type name. 060-007: a
// completion event needs no Trigger: a completion transition has none (14.2.3.8.3, Transition
// IsCompletion), and a deferrable trigger (14.5.9) is a Trigger on the deferred signal type.
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// The signal event that can fire a <see cref="Transition"/> (UML 2.5.1 Trigger, 14.2.3.8).
/// </summary>
public sealed class Trigger
{
  internal Trigger(Type signalType)
  {
    SignalType = signalType;
  }

  /// <summary>
  /// Gets the signal type whose occurrence enables the trigger.
  /// </summary>
  public Type SignalType { get; }

  /// <summary>
  /// Gets the trigger name, which is the signal type name.
  /// </summary>
  public string Name => SignalType.Name;
}
