#region Purpose
// Collect the target, guard and effect shared by the three fluent transition builders.
#endregion
#region Design
// Each builder exposes only its legal targets and typed delegates. The draft checks multiplicity
// before the builder takes an immutable snapshot for the state declaration.
#endregion

namespace TimeWarp.Ramani;

internal sealed class TransitionDraft<TState>(string description) where TState : struct, Enum
{
  public TransitionTarget<TState>? TransitionTarget { get; private set; }

  public bool IsElse { get; private set; }

  private Delegate? GuardDelegate;
  private Delegate? EffectDelegate;

  public void SetTarget(TransitionTarget<TState> transitionTarget)
  {
    if (TransitionTarget is not null)
    {
      string existing = TransitionTarget switch
      {
        TransitionTarget<TState>.Internal => "is internal",
        TransitionTarget<TState>.StateTarget stateTarget => $"already targets '{stateTarget.Id}'",
        TransitionTarget<TState>.Branch branch => $"already targets '{branch.Name}'",
        TransitionTarget<TState>.ExitPoint exitPoint => $"already targets '{exitPoint.Name}'",
      };
      throw new InvalidOperationException
      (
        $"{description} {existing}. A Transition has a single target Vertex (UML 2.5.1 14.2.3.8)."
      );
    }

    TransitionTarget = transitionTarget;
  }

  public void SetGuard(Delegate? guardDelegate)
  {
    if (GuardDelegate is not null || IsElse)
    {
      throw new InvalidOperationException
      (
        $"{description} already has a guard. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 guard 0..1)."
      );
    }

    GuardDelegate = guardDelegate;
    IsElse = guardDelegate is null;
  }

  public void SetEffect(Delegate effectDelegate)
  {
    if (EffectDelegate is not null)
    {
      throw new InvalidOperationException
      (
        $"{description} already has an effect. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 effect 0..1)."
      );
    }

    EffectDelegate = effectDelegate;
  }

  public TransitionDeclaration<TState> Complete(Type? signalType = null, Type? faultType = null, string? viaExitName = null) =>
    new(signalType, TransitionTarget ?? throw new InvalidOperationException($"{description} has no target."), EffectDelegate, GuardDelegate, IsElse)
    {
      FaultType = faultType,
      ViaExitName = viaExitName,
    };
}
