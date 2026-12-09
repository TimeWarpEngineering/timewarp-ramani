#region Purpose
// Whether an occurrence is the send or the receive of a message.
#endregion

#region Design
// Send:
// The send event on the sender lifeline.
//
// Receive:
// The receive event on the receiver lifeline.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public enum OccurrenceKind
{
  Send,

  Receive,
}
