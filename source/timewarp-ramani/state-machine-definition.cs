#region Purpose
// The built Ramani state machine: the UML 2.5.1 StateMachine metaclass as an object model.
#endregion
#region Design
// 14.2.3.1 and 14.5.10. A behavior StateMachine comprises one or more Regions (Figure 14.1,
// `region 1..*`). Phase 0 and phase 1 build exactly one top region, named after the machine.
// The type is called StateMachineDefinition, not StateMachine, because the runtime instance that
// holds an active state configuration is the generated partial class; this object is its
// definition. StateType and ContextType keep the generic arguments of the chain without making the
// definition generic, so one non-generic type can be hashed, journaled and inspected.
// Typeof values are AOT-safe; nothing here reflects over them.
// 060-009: ConnectionPoints are the machine's entry and exit point Pseudostates (14.5.10
// connectionPoint, constraint connection_points: kinds entryPoint and exitPoint only), in declaration
// order. An entry point's one outgoing transition and every transition into an exit point are in the
// top region's transitions.
// Task 012: RefuseOthers keeps the machine-wide default refusal beside the UML model, as State.RefuseOthers
// does for one state (UML has no refusal); it is the RefuseOthers of the implicit top state.
//
// Name:
// Gets the machine name given to Machine.Named{TState, TContext}(string).
//
// StateType:
// Gets the enum type whose members are the state ids.
//
// ContextType:
// Gets the type passed to the machine's behaviors.
//
// Regions:
// Gets the top-level regions. There is at least one.
//
// ConnectionPoints:
// Gets the entry and exit point pseudostates through which a containing submachine state enters
// and leaves this machine (UML 2.5.1 14.5.10 connectionPoint).
//
// IsExhaustive:
// Gets a value indicating whether the chain called `.Exhaustive()`: the generator then proves that
// every state decides every signal of the machine's signal universe (task 008).
//
// DeclaredSignals:
// Gets the signal types declared with `.Signals<...>()`, in declaration order (task 008). The
// generator adds them to the signal types the chain mentions to form the signal universe.
//
// RefuseOthers:
// Gets the reason factory of the machine-wide `RefuseOthers` (task 012), a `Func<TContext, TState,
// ISignal, string>`, or null when the machine has none. It refuses every signal that no active
// state decides, after every state-level `RefuseOthers`.
#endregion

namespace TimeWarp.Ramani;

public sealed class StateMachineDefinition
{
  internal StateMachineDefinition
  (
    string name,
    Type stateType,
    Type contextType,
    IReadOnlyList<Region> regions,
    IReadOnlyList<Pseudostate>? connectionPoints = null
  )
  {
    ConnectionPoints = connectionPoints ?? [];
    Name = name;
    StateType = stateType;
    ContextType = contextType;
    Regions = regions;
  }

  public string Name { get; }

  public Type StateType { get; }

  public Type ContextType { get; }

  public IReadOnlyList<Region> Regions { get; }

  public IReadOnlyList<Pseudostate> ConnectionPoints { get; }

  public bool IsExhaustive { get; internal init; }

  public IReadOnlyList<Type> DeclaredSignals { get; internal init; } = [];

  public Delegate? RefuseOthersDelegate { get; internal init; }
}
