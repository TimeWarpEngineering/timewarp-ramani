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
// Pseudostates are the region's choice and junction vertices with their branches.
// 060-006: States is every state of every region, in declaration order (a composite before its
// substates); each StateModel names its Parent, so the hierarchy is a parent table rather than a
// RegionModel tree (one region per composite until then). IsHierarchical is true when any state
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
// Task 012: MachineRefuseOthersActivityModel is the machine builder's `.RefuseOthers(...)`; it counts as
// a refusal (HasRefusals), so Dispatch returns the step outcome.
//
// Usings are the author file's non-global using directives, copied into the generated file so
// lambda bodies bind the same way. Everything is strings, records and EquatableArray, so equality
// is by value and incremental caching works.
//
// HasDeferrals:
// Features. A machine that uses none of them is emitted exactly as before.
//
// HasRefusals:
// A state with `.Refuse<T>(reason)` or `.RefuseOthers(...)`. Dispatch then returns the step
// outcome (Refused is a third answer), even without the run-to-completion pump.
//
// HasRefuseOthers:
// A state-level `.RefuseOthers(...)` (DefaultRefusalOf); the machine-wide one is
// MachineRefuseOthersActivityModel.
//
// MachineRefuseOthersActivityModel:
// The machine-wide `.RefuseOthers(...)` reason factory of (context, state, signal), or null.
// Dispatch asks it after the whole active chain, state-level RefuseOthers included, so with it no
// signal is ever Ignored.
//
// HasRefuseStep:
// A step of this machine can be Refused, by its own rows or by a submachine that
// refused the signal (the containing machine reports it). Emits StepRefusal, Refuse and the step's Reason.
//
// HasCompletions:
// A submachine's exit or completion reaches its submachine state through the completion pool.
//
// ConnectionPointsEquatableArray:
// The machine's entry and exit points, in declaration order.
//
// IsSubmachine:
// Set by RamaniGenerator.Resolve when another machine of the compilation uses this one as a submachine.
//
// HasSubmachineProtocol:
// The submachine protocol (EnterVia_, DispatchAsSubmachine, ...) is emitted for a machine that declares
// a connection point or is used as a submachine; any other machine keeps its code.
//
// HasOrthogonalStates:
// A state with two or more regions.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record MachineModel
(
  string? Namespace,
  EquatableArray<string> TypeHeadersEquatableArray,
  string TypeName,
  string MachineName,
  string StateTypeName,
  string ContextTypeName,
  EquatableArray<string> CompilationUnitUsingsEquatableArray,
  EquatableArray<string> NamespaceUsingsEquatableArray,
  string? InitialState,
  EquatableArray<StateModel> StatesEquatableArray,
  EquatableArray<TransitionModel> TransitionsEquatableArray,
  EquatableArray<PseudostateModel> PseudostatesEquatableArray,
  EquatableArray<TriggerModel> TriggersEquatableArray,
  LocationInfo LocationInfo
)
{
  public bool IsHierarchical => StatesEquatableArray.Any(static stateModel => stateModel.Parent is not null);

  public bool HasDeferrals => StatesEquatableArray.Any(static stateModel => stateModel.DeferredEquatableArray.Length > 0);

  public bool HasInvariants => StatesEquatableArray.Any(static stateModel => stateModel.InvariantsEquatableArray.Length > 0);

  public bool HasRefusals => StatesEquatableArray.Any(static stateModel => stateModel.HasRefusals) || MachineRefuseOthersActivityModel is not null;

  public bool HasRefuseOthers => StatesEquatableArray.Any(static stateModel => stateModel.RefuseOthersActivityModel is not null);

  public ActivityModel? MachineRefuseOthersActivityModel { get; init; }

  public bool DispatchReturnsOutcome => HasRunToCompletionPump || HasRefusals;

  public bool HasRefuseStep => HasRefusals || HasSubmachineStates;

  public bool HasCompletions => TransitionsEquatableArray.Any(static transitionModel => transitionModel.IsCompletion) || HasSubmachineStates;

  public bool HasDoActivities => StatesEquatableArray.Any(static stateModel => stateModel.DoActivityModel is not null);

  public bool HasFaults => TransitionsEquatableArray.Any(static transitionModel => transitionModel.IsFault);

  public bool HasRunToCompletionPump => HasDeferrals || HasInvariants || HasCompletions || HasDoActivities;

  public EquatableArray<ConnectionPointModel> ConnectionPointsEquatableArray { get; init; }

  public bool IsSubmachine { get; init; }

  public bool HasSubmachineStates => StatesEquatableArray.Any(static stateModel => stateModel.SubmachineModel is not null);

  public bool HasSubmachineProtocol => ConnectionPointsEquatableArray.Length > 0 || IsSubmachine;

  public bool HasOrthogonalStates => StatesEquatableArray.Any(static stateModel => stateModel.IsOrthogonal);

  public string HintName => $"{(Namespace is null ? string.Empty : Namespace + ".")}{TypeName}.Ramani.g.cs";
}
