#region Purpose
// Whether an occurrence is the send or the receive of a message.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// The end of a message an occurrence stands for.
/// </summary>
public enum OccurrenceKind
{
  /// <summary>The send event on the sender lifeline.</summary>
  Send,

  /// <summary>The receive event on the receiver lifeline.</summary>
  Receive,
}
