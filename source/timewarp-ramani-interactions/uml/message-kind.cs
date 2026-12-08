#region Purpose
// Whether a message has both ends, only a send, or only a receive.
#endregion

#region Design
// Complete:
// The message has a sender and a receiver.
//
// Lost:
// The send is known and the receive is not (a lost message).
//
// Found:
// The receive is known and the send is not (a found message).
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public enum MessageKind
{
  Complete,

  Lost,

  Found,
}
