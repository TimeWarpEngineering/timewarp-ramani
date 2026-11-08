#region Purpose
// How a message is sent: call, signal, reply, create, or delete.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// The sort of a <see cref="Message"/> (UML 2.5.1 MessageSort).
/// </summary>
public enum MessageSort
{
  /// <summary>A synchronous call. The sender waits for a reply.</summary>
  SynchronousCall,

  /// <summary>An asynchronous signal. The sender does not wait.</summary>
  AsynchronousSignal,

  /// <summary>A reply to an earlier synchronous call.</summary>
  Reply,

  /// <summary>A message that creates the receiver's lifeline.</summary>
  Create,

  /// <summary>A message that destroys the receiver's lifeline.</summary>
  Delete,
}
