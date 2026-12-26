#region Purpose
// Each transition ends at exactly one vertex, resolved when the machine is built.
#endregion
#region Design
// State targets share the cross-region check. Choice and junction targets count as incoming
// transitions to a named pseudostate. An internal transition resolves to the source itself.
#endregion

namespace TimeWarp.Ramani;

internal closed record TransitionTarget<TState> where TState : struct, Enum
{
  internal closed record StateTarget(TState Id) : TransitionTarget<TState>;

  internal sealed record External(TState Id) : StateTarget(Id);

  internal sealed record Local(TState Id) : StateTarget(Id);

  internal sealed record History(TState Id) : StateTarget(Id);

  internal sealed record Internal : TransitionTarget<TState>;

  internal closed record Branch(string Name) : TransitionTarget<TState>;

  internal sealed record Choice(string Name) : Branch(Name);

  internal sealed record Junction(string Name) : Branch(Name);

  internal sealed record ExitPoint(string Name) : TransitionTarget<TState>;
}
