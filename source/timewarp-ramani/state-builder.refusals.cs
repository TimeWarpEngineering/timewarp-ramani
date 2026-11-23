#region Purpose
// The state builder verbs of task 008 and task 034: `.Refuse<TSignal>(reason)`, the context factory
// overload, and `.RefuseOthers(reason)`.
#endregion
#region Design
// Task 008 (re-homed from timewarp-taratibu 068, ganda 551-003 review M12). UML 2.5.1 14.2.3.9.1
// discards a signal that enables no transition and is not deferred, and Ramani keeps that default:
// such a signal is Ignored (MachineStepOutcome.Ignored, the SignalIgnored event, OnUnhandled). A
// refusal is the other answer: the author decided, for this state, that the signal is not legal here,
// and says why. Refused is reported apart from Ignored everywhere (step outcome, MachineStep.Reason,
// the SignalRefused event, SignalsRefusedIn, the Mermaid diagram), because an Ignored signal may be
// a forgotten pair and a Refused one never is. A refusal fires no transition and runs no behavior;
// for the UML model the occurrence is consumed exactly as a discard is.
//
// `.Refuse<TSignal>(reason)` is an explicit row. The reason is a compile-time constant string, emitted
// as a literal, or a factory `Func<TContext, string>` (task 034) that the generated machine calls with
// the context when the signal is refused. A constant reason is hashed as text. A factory is hashed like
// RefuseOthers, and only when present, so a machine that declares none keeps its definition hash. A
// factory that also takes the signal is not a second overload: the emitted call would need a typed
// signal argument, which is a different path. The row has the
// priority of a transition of its state (14.2.3.9.4): dispatch walks the active states innermost
// first, and at each state its enabled transitions are tried, then its explicit refusals, then its
// deferral. So a substate's refusal shadows a container's transition on that signal, as a substate's
// internal transition would, and a guarded transition beside a refusal of the same type falls back
// to the refusal when every guard is false. A signal of a subtype (14.2.3.9.2) is refused too; with
// two listed types that match, the most specific wins. A state lists a type once, and a state does
// not both defer and refuse one type (Build throws; the generator reports SM023). A refusal behind an
// unguarded transition (or an Else) on the same type or a supertype never takes effect: SM030.
//
// `.RefuseOthers(reason)` is a `default:` arm. Its reason factory, Func<TContext, ISignal, string>,
// builds the reason for whatever signal reaches it. It is consulted only after the whole active
// chain (the innermost state and every container) has no enabled transition, no explicit refusal and
// no deferral, and then the innermost active state that declares one answers. Rejected: consulting it
// at its own level, like an explicit row. A composite's substates would then swallow every signal the
// composite itself handles, so RefuseOthers on a substate could never coexist with transitions on its
// containers. As with a C# `switch` default, RefuseOthers decides every remaining pair of its state
// with one generic reason, so it satisfies `.Exhaustive()` for that state while hiding a pair the
// author forgot (an accepted trade, task 008 design review); the generator notes it with SM029 in an
// exhaustive machine. Rejected: a refusal that throws (UML has no such outcome, and OnUnhandled already
// lets a host throw).
//
// In a machine used as a submachine (060-009) a refusal consumes the signal like a substate's refusal
// does: the containing machine reports Refused with the submachine's reason, and the submachine
// state's own rows do not run (task 008 review M3). An ignored signal still falls through to them.
// The events are raised only by a machine that is not running as a submachine, so a refusal is
// raised once, by the outermost machine.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateBuilder<TState, TContext>
  where TState : struct, Enum
{
  private readonly List<StateRefusal> RefusalDeclarations = [];
  private Func<TContext, ISignal, string>? RefuseOthersReason;

  /// <summary>
  /// Refuses <typeparamref name="TSignal"/> in this state with <paramref name="reason"/>: a signal of that
  /// type (or a subtype) that enables no transition of this state is refused, not ignored. The step reports
  /// <see cref="MachineStepOutcome.Refused"/> with the reason, and the generated machine raises <c>SignalRefused</c>.
  /// </summary>
  /// <typeparam name="TSignal">The signal type to refuse.</typeparam>
  /// <param name="reason">The reason. The generator reads it as a compile-time constant.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the type is already refused or deferred here.</exception>
  public StateBuilder<TState, TContext> Refuse<TSignal>(string reason)
    where TSignal : ISignal
  {
    ArgumentException.ThrowIfNullOrEmpty(reason);
    ThrowIfAlreadyRefusedOrDeferred<TSignal>();
    RefusalDeclarations.Add(new StateRefusal(new Trigger(typeof(TSignal)), reason));
    return this;
  }

  /// <summary>
  /// Refuses <typeparamref name="TSignal"/> in this state with a reason the factory builds from the context.
  /// A signal of that type (or a subtype) that enables no transition of this state is refused, not ignored.
  /// The step reports <see cref="MachineStepOutcome.Refused"/> with the factory's text, and the generated
  /// machine raises <c>SignalRefused</c>. The factory is a static method or a lambda that captures nothing.
  /// </summary>
  /// <typeparam name="TSignal">The signal type to refuse.</typeparam>
  /// <param name="reason">Builds the refusal reason from the context.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the type is already refused or deferred here.</exception>
  public StateBuilder<TState, TContext> Refuse<TSignal>(Func<TContext, string> reason)
    where TSignal : ISignal
  {
    ArgumentNullException.ThrowIfNull(reason);
    ThrowIfAlreadyRefusedOrDeferred<TSignal>();
    RefusalDeclarations.Add(new StateRefusal(new Trigger(typeof(TSignal)), Reason: null) { ReasonFactory = reason });
    return this;
  }

  private void ThrowIfAlreadyRefusedOrDeferred<TSignal>()
    where TSignal : ISignal
  {
    foreach (StateRefusal existing in RefusalDeclarations)
    {
      if (existing.Trigger.SignalType == typeof(TSignal))
      {
        throw new InvalidOperationException($"State '{Id}' already refuses {typeof(TSignal).Name}. A state lists each refused signal type once.");
      }
    }

    if (DeferredTypes.Contains(typeof(TSignal)))
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' defers {typeof(TSignal).Name} and cannot also refuse it. A deferred signal is kept for later; a refused one is consumed."
      );
    }
  }

  /// <summary>
  /// Refuses every signal that nothing else in the active configuration decides: no transition, no
  /// explicit refusal and no deferral of this state or of any state that contains it. The reason factory
  /// builds the reason. This is a <c>default:</c> arm: it satisfies <c>.Exhaustive()</c> for this state
  /// but hides a forgotten pair behind a generic reason.
  /// </summary>
  /// <param name="reason">Builds the refusal reason from the context and the refused signal.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the state already refuses others.</exception>
  public StateBuilder<TState, TContext> RefuseOthers(Func<TContext, ISignal, string> reason)
  {
    ArgumentNullException.ThrowIfNull(reason);
    if (RefuseOthersReason is not null)
    {
      throw new InvalidOperationException($"State '{Id}' already declares RefuseOthers. A state has one default refusal.");
    }

    RefuseOthersReason = reason;
    return this;
  }

  private void ThrowIfRefused(Type signalType)
  {
    foreach (StateRefusal existing in RefusalDeclarations)
    {
      if (existing.Trigger.SignalType == signalType)
      {
        throw new InvalidOperationException
        (
          $"State '{Id}' refuses {signalType.Name} and cannot also defer it. A deferred signal is kept for later; a refused one is consumed."
        );
      }
    }
  }
}
