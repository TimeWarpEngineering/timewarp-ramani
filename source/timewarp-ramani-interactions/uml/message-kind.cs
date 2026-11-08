#region Purpose
// Whether a message has both ends, only a send, or only a receive.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// The kind of a <see cref="Message"/> (UML 2.5.1 MessageKind).
/// </summary>
public enum MessageKind
{
  /// <summary>The message has a sender and a receiver.</summary>
  Complete,

  /// <summary>The send is known and the receive is not (a lost message).</summary>
  Lost,

  /// <summary>The receive is known and the send is not (a found message).</summary>
  Found,
}
