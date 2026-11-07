#region Purpose
// Equatable model of one machine chain: where to emit it and the flat UML model read from the chain.
#endregion
#region Design
// Decision (b), 060-001: a chain maps to the partial class that lexically contains it. TypeHeaders
// are the `partial` declaration headers from the outermost containing type down to the machine
// type, so nested and generic containers re-open correctly.
//
// The UML part follows the draft's metamodel mapping, trimmed to phase 1 (one top region, so no
// RegionModel yet): States (State and FinalState), Transitions, Triggers (deduplicated by signal
// type, as the metamodel's GetEnsuredSignalTrigger does), and InitialState, the target of the
// region's initial pseudostate (null when the chain has no `.Initial`, reported as SM004).
// Pseudostates (060-004) are the region's choice and junction vertices with their branches.
// 060-006: States is every state of every region, in declaration order (a composite before its
// substates); each StateModel names its Parent, so the hierarchy is a parent table rather than a
// RegionModel tree (one region per composite until 060-010). IsHierarchical is true when any state
// has a parent; the emitter keeps the flat dispatch code for machines where it is false.
//
// 060-007: HasDeferrals, HasInvariants and HasCompletions select the phase-4 event pump in the
// emitter; a machine with none of them keeps its earlier emitted code.
// 060-008: HasDoActivities adds the event pump (MachineMailbox) and the doActivity plumbing; it also
// selects the run-to-completion pump, because a doActivity's end is a step.
// 060-009: ConnectionPoints (entry and exit points), IsSubmachine (set across machines by Resolve) and
// HasSubmachineProtocol select the submachine surface; HasSubmachineStates selects the containing side.
// A machine with a submachine state counts as HasCompletions: the submachine's exit or completion
// reaches the submachine state through the completion pool (see the emitter's 060-009 Design).
//
// 060-010: HasOrthogonalStates selects the orthogonal emitter (machine-emitter.orthogonal.cs); a
// machine without a state of two or more regions keeps the code above.
// Task 012: MachineRefuseOthers is the machine builder's `.RefuseOthers(...)`; it counts as a refusal
// (HasRefusals), so Dispatch returns the step outcome.
//
// Usings are the author file's non-global using directives, copied into the generated file so
// lambda bodies bind the same way. Everything is strings, records and EquatableArray, so equality
// is by value and incremental caching works.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record MachineModel
(
  string? Namespace,
  EquatableArray<string> TypeHeaders,
  string TypeName,
  string MachineName,
  string StateTypeName,
  string ContextTypeName,
  EquatableArray<string> CompilationUnitUsings,
  EquatableArray<string> NamespaceUsings,
  string? InitialState,
  EquatableArray<StateModel> States,
  EquatableArray<TransitionModel> Transitions,
  EquatableArray<PseudostateModel> Pseudostates,
  EquatableArray<TriggerModel> Triggers,
  LocationInfo Location
)
{
  public bool IsHierarchical => States.Any(static state => state.Parent is not null);

  // 060-007 features. A machine that uses none of them is emitted exactly as before.
  public bool HasDeferrals => States.Any(static state => state.Deferred.Length > 0);

  public bool HasInvariants => States.Any(static state => state.Invariants.Length > 0);

  // Task 008: a state with `.Refuse<T>(reason)` or `.RefuseOthers(...)`. Dispatch then returns the step
  // outcome (Refused is a third answer), even without the run-to-completion pump.
  public bool HasRefusals => States.Any(static state => state.HasRefusals) || MachineRefuseOthers is not null;

  // A state-level `.RefuseOthers(...)` (DefaultRefusalOf); the machine-wide one is MachineRefuseOthers.
  public bool HasRefuseOthers => States.Any(static state => state.RefuseOthers is not null);

  // Task 012: the machine-wide `.RefuseOthers(...)` reason factory of (context, state, signal), or null.
  // Dispatch asks it after the whole active chain, state-level RefuseOthers included, so with it no
  // signal is ever Ignored.
  public ActivityModel? MachineRefuseOthers { get; init; }

  public bool DispatchReturnsOutcome => HasRunToCompletionPump || HasRefusals;

  // Task 008 review M3: a step of this machine can be Refused, by its own rows or by a submachine that
  // refused the signal (the containing machine reports it). Emits StepRefusal, Refuse and the step's Reason.
  public bool HasRefuseStep => HasRefusals || HasSubmachineStates;

  // 060-009: a submachine's exit or completion reaches its submachine state through the completion pool.
  public bool HasCompletions => Transitions.Any(static transition => transition.IsCompletion) || HasSubmachineStates;

  public bool HasDoActivities => States.Any(static state => state.DoActivity is not null);

  public bool HasFaults => Transitions.Any(static transition => transition.IsFault);

  public bool HasRunToCompletionPump => HasDeferrals || HasInvariants || HasCompletions || HasDoActivities;

  // 060-009: the machine's entry and exit points, in declaration order.
  public EquatableArray<ConnectionPointModel> ConnectionPoints { get; init; }

  // 060-009: set by RamaniGenerator.Resolve when another machine of the compilation uses this one as a submachine.
  public bool IsSubmachine { get; init; }

  public bool HasSubmachineStates => States.Any(static state => state.Submachine is not null);

  // The submachine protocol (EnterVia_, DispatchAsSubmachine, ...) is emitted for a machine that declares
  // a connection point or is used as a submachine; any other machine keeps its code.
  public bool HasSubmachineProtocol => ConnectionPoints.Length > 0 || IsSubmachine;

  // 060-010: a state with two or more regions.
  public bool HasOrthogonalStates => States.Any(static state => state.IsOrthogonal);

  public string HintName => $"{(Namespace is null ? string.Empty : Namespace + ".")}{TypeName}.Ramani.g.cs";
}
