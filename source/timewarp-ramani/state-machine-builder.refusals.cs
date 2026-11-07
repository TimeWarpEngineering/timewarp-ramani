#region Purpose
// The machine builder verb of task 012: a machine-wide `.RefuseOthers(reason)`, the default refusal for
// every (state, signal) pair that nothing on the active chain decides.
#endregion
#region Design
// Task 012 (filed from ganda task 566). A host whose rule is "anything not handled here is refused,
// never silently ignored" had to repeat `.RefuseOthers` on every top-level state, or wrap every state
// in an artificial root composite (a nesting level on every state path and a changed definition hash,
// only to host one refusal). The machine-wide form is the same as a RefuseOthers on UML's implicit top
// state, whose region contains every state, so it adds no new semantics.
//
// Dispatch. It is consulted last: after the whole active chain has no enabled transition, no explicit
// refusal, no deferral and no state-level RefuseOthers (the innermost declarer still answers first). In
// an orthogonal machine it comes after every active leaf's state-level RefuseOthers. The step is then
// Refused with its reason, SignalRefused is raised and the journal row is a refusal, exactly as for a
// state-level refusal; OnUnhandled never runs. A signal outside the signal universe is refused too.
//
// Reason factory: Func<TContext, TState, ISignal, string>. The state-level factory has no state
// parameter because its state is implied; here the state is the point (ganda's per-state messages,
// "PrMerged is not legal in Backlog"), so the factory gets the innermost active state. In an orthogonal
// machine that is the first active leaf in configuration order (the leaf of the first region); the full
// configuration is on the SignalRefused payload. Rejected: passing the MachineConfiguration. It holds
// state names as strings, so a host would parse them back into TState to build a message.
//
// Exhaustiveness. A machine-wide RefuseOthers decides every pair, so SM027 and SM028 never fire, but
// `.Exhaustive()` then proves nothing per state: the proof is supplied by the fallback, not by
// per-state decisions. The generator says so with SM029 (Info), once. A machine that declares it and
// also implements OnUnhandled has a hook that can never run: SM031 (Warning) names both.
//
// Queries and diagrams. The per-state queries do not change (SignalsHandledIn, SignalsRefusedIn and
// RefusesOthers(state) never synthesize a row per state); the generated MachineRefusesOthers property
// answers for the machine, and Mermaid and Pele draw it once, as a machine-level note. The definition
// keeps it on StateMachineDefinition.RefuseOthers.
//
// A second call throws InvalidOperationException and the generator reports SM023, as for a second
// state-level RefuseOthers.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateMachineBuilder<TState, TContext>
  where TState : struct, Enum
{
  private Func<TContext, TState, ISignal, string>? MachineRefuseOthersReason;

  /// <summary>
  /// Refuses, machine-wide, every signal that nothing in the active configuration decides: no transition,
  /// explicit refusal, deferral or state-level <c>RefuseOthers</c> of any active state. It is the
  /// <c>RefuseOthers</c> of the machine's implicit top state, consulted after every state-level one.
  /// It satisfies <c>.Exhaustive()</c> for every state with the fallback, not with per-state decisions.
  /// </summary>
  /// <param name="reason">
  /// Builds the refusal reason from the context, the innermost active state (in an orthogonal machine,
  /// the first active leaf) and the refused signal.
  /// </param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the machine already refuses others.</exception>
  public StateMachineBuilder<TState, TContext> RefuseOthers(Func<TContext, TState, ISignal, string> reason)
  {
    ArgumentNullException.ThrowIfNull(reason);
    if (MachineRefuseOthersReason is not null)
    {
      throw new InvalidOperationException($"Machine '{Name}' already declares a machine-wide RefuseOthers. A machine has one default refusal.");
    }

    MachineRefuseOthersReason = reason;
    return this;
  }
}
