#region Purpose
// How a message is sent: call, signal, reply, create, or delete.
#endregion

#region Design
// SynchronousCall:
// A synchronous call. The sender waits for a reply.
//
// AsynchronousSignal:
// An asynchronous signal. The sender does not wait.
//
// Reply:
// A reply to an earlier synchronous call.
//
// Create:
// A message that creates the receiver's lifeline.
//
// Delete:
// A message that destroys the receiver's lifeline.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public enum MessageSort
{
  SynchronousCall,

  AsynchronousSignal,

  Reply,

  Create,

  Delete,
}
