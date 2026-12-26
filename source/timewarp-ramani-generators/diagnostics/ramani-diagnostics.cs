#region Purpose
// Diagnostic descriptors for the Ramani generator.
#endregion
#region Design
// Ids follow the parent draft's table (SM001-SM021). Phase 1 implements:
//   SM001 Warning  unreachable state. The draft said Error; UML 2.5.1 has no reachability
//                  constraint on a Region or State (14.2.3, 14.5), and the task-phase example has
//                  states reached only by Restore (PrOpen, Merged: an external fact puts the task
//                  there). A Warning keeps valid UML models compiling. Rejected: Error (rejects
//                  valid models), no diagnostic (hides typos in targets).
//   SM002 Error    duplicate transition: two transitions from one source on one signal type with the
//                  same guard (both unguarded, both Else, or the same guard method or lambda text),
//                  whatever their targets (the draft's "same source, trigger, guard"). 060-004 added
//                  the guard to the key.
//   SM003 Error    nondeterministic transition, the draft's "two enabled transitions with the same
//                  source", detected at build time. Phase 1 has no guards, so the detectable case
//                  is one state with transitions on two incomparable signal types that one signal
//                  can match (two interfaces, or an interface and an unsealed class): UML 2.5.1
//                  14.2.3.9.2 enables both, 14.2.3.9.3 makes them conflict and 14.2.3.9.4 gives
//                  them no priority, so UML would pick one arbitrarily. Review 060-002
//                  M1. 060-004 extends SM003 to guards: an unguarded transition (or one whose guard is
//                  the literal `true`) beside any other transition of the same state on the same
//                  signal type provably overlaps it, and so does a literal-`true` branch of a choice
//                  or junction beside any other non-else branch (review 060-004 M1; {1} names the
//                  state or the pseudostate). Guards the generator cannot compare are checked
//                  at run time (the dispatch throws when two hold; see StateMachineBuilder Design).
//                  Rejected: choosing by arm or declaration order, or `.Priority(n)` (an arbitrary
//                  pick the diagram cannot show).
//   SM004 Error    no initial pseudostate (14.2.3.2 default activation; Ramani deems it ill defined).
//                  This includes the region of a composite state.
//   SM005 Error    the initial transition has a guard or a trigger (14.5.6.7 outgoing_from_initial).
//                  The builder gives the initial transition no When/Else/On, so such a chain does not
//                  compile; SM005 names the UML rule (see machine-interpreter.cs). 060-004.
//   SM006 Error    a choice or junction with no Else whose guards are not provably exhaustive
//                  (provable only when a branch guard is the literal `true`, and that branch is the
//                  only non-else branch, otherwise SM003). For a choice, 14.2.3.7
//                  makes a choice with no true guard ill formed; for a junction, the compound
//                  transition would silently not be enabled. Error for both, as in the draft: the
//                  author states the fallback. Rejected: Warning for junctions (a discard the author
//                  did not write down). 060-004.
//   SM007 Error a history pseudostate outside a composite state: `.History(...)` on the
//                  machine builder (the call does not bind, like SM005, and the interpreter names the
//                  rule) or on a state that has no substates. UML 2.5.1 14.2.3.7: "can only be defined
//                  for composite States". Error, as in the draft: the model is ill formed.
//   SM008 Warning a history pseudostate with no default (`@default:` omitted). Legal UML:
//                  on the first history entry, or when the remembered substate is a FinalState, the
//                  region's default entry applies (14.2.3.4.5). A Warning, as in the draft, because the
//                  author may not have meant "start over" there; the review loop example names its
//                  default explicitly (Classify), so a resume never relaunches the review.
//   SM010 Warning  non-final state with no outgoing transitions (dead end). 060-006: a state is not a
//                  dead end when an ancestor has an outgoing transition, and composite states are not
//                  checked (their active substate handles signals first).
//   SM012 Error    the generator cannot read part of the chain: an unrecognized call (fail fast, like
//                  Nuru), or an argument that is not a constant it can read (a state that is not an
//                  enum member, a non-constant name, a behavior that is not a static method or a
//                  non-capturing lambda).
//   SM013 Error    a guard is not a static method or a non-capturing, non-async lambda.
//                  Separate from SM012 because the reason is purity, not readability: a guard that
//                  captures or reads an instance can see state outside (context, signal), so the
//                  generator cannot treat it as the pure condition UML requires (14.2.3.8).
// Phase 4, ids from the draft's table:
//   SM014 Error    a state defers a signal type that it also handles with a transition group that is
//                  always enabled (an unguarded row, or an Else, including one into a junction), on that type or a
//                  supertype. Dispatch fires an enabled transition of a state before it consults the
//                  state's deferral (UML 2.5.1 14.2.3.4.4 Deferred Events: a transition "whose source
//                  is the deferring State" overrides the deferral), so the deferral is dead. With only
//                  guarded rows it is the fallback when every guard is false, which is legal. Error, as
//                  in the draft: the declaration has no effect and states the opposite of what happens.
//   SM015 Error    a completion transition with a trigger (14.2.3.8.3: a completion transition has an
//                  implicit trigger, its completion event). The builder has no way to add one, so
//                  `.OnCompletion().On<T>()` does not bind and the interpreter names the rule (like
//                  SM005); a two-parameter guard lambda on a completion transition, which expects a
//                  triggering signal, is SM015 too.
//   SM016 Warning  a completion transition from a composite state whose region has no FinalState, so
//                  the state never completes (14.2.3.8.3, 14.2.3.6). Warning, as in the draft: legal
//                  UML, the transition is only dead. The draft also flagged a simple state with no Do;
//                  14.2.3.8.3 says such a state completes on entry, so it is not flagged (spec over
//                  draft). 060-008: a simple state with a doActivity completes when the activity
//                  completes, which it can, so it is not flagged either.
// Phase 5, cross-machine checks run by RamaniGenerator.Resolve once every chain of the
// compilation is read (a submachine is another machine's chain):
//   SM017 Error    a `.ViaEntry(name)` or `.ViaExit(name, ...)` names an entry or exit point the
//                  submachine does not declare, or the submachine type has no machine chain in this
//                  compilation (then it declares no point at all). 14.5.9.8 entry_or_exit, 14.5.4
//                  entry_pseudostates / exit_pseudostates. Error: the generated code would call an
//                  EnterVia_ member that does not exist.
//   SM018 Warning  an exit point of the submachine with no `.ViaExit` binding on the submachine state.
//                  Warning, as in the draft: the machine runs until the submachine reaches that exit
//                  point, and then the step throws (the transition has nowhere to go).
//   SM021 Error    a machine that is, directly or through other submachines, its own submachine. UML
//                  2.5.1 has no rule against it, but a submachine state holds a live instance of its
//                  machine, so the active configuration would nest without end. Static only: it
//                  rejects A containing A, not a long finite chain (example.md, Recursion depth).
//   SM025 Error    a feature 060-009 does not support with submachines: deferral, state invariants or
//                  a doActivity inside a machine used as a submachine (or declaring connection points),
//                  and deferral or a doActivity in a machine that has a submachine state. A later child
//                  lifts it; the message names the feature. A submachine state's context type that
//                  differs from its machine's is SM023 (Build throws). Also SM025: deep history of a
//                  composite that can remember a submachine state, because the history slot would enter
//                  the submachine again instead of restoring its configuration (14.2.3.4.5, 14.2.3.4.7).
//                  Shallow history over a submachine state is allowed. History inside a submachine
//                  is lost when restoring an inactive submachine, so both kinds are rejected there.
//   SM019 Error    an invariant attached to a pseudostate (initial, choice, junction) or a final state.
//                  A Pseudostate is not a State and owns no stateInvariant (14.5.9); a FinalState has no
//                  behaviors (14.5.2.5) and no outgoing transition, so no violation could be handled.
//                  The builder gives them no Invariant, so the call does not bind (like SM005).
//   SM020 Error    an invariant condition that is not a static method or a non-capturing, non-async
//                  lambda: the SM013 rule, because an invariant is evaluated many times per step and
//                  must be a pure function of the context.
// New ids, next free after the draft's SM021:
//   SM022 Warning  the chain cannot generate a machine type (container not a non-static partial
//                  class, top-level statements, or a second chain in the same type; 060-009: a
//                  submachine, directly or through others, has an error). Warning, not
//                  Error: the run-time definition from Build() is still valid; only code generation
//                  is skipped. Closes the 060-001 follow-up that left these cases silent.
//   SM023 Error    the chain breaks a rule Build() enforces at run time (duplicate state id, second
//                  Initial, undeclared target, missing or second GoTo, second Entry/Exit/Effect).
//                  Generating code for it would not compile; the message names the UML rule.
//   SM024 Warning a `.OnFault()` transition on a state where no doActivity can fault: neither
//                  the state nor any state inside it declares `.Do(...)`. The row can never fire.
//                  Warning, like SM016: the machine still runs.
//   SM032 Warning  a `.OnViolation()` or `.On<InvariantViolated>()` row can never fire if neither
//                  its source state nor any state inside it declares an invariant. Like SM024,
//                  this is a warning because the machine still runs.
// 060-010, orthogonal regions:
//   SM011 Error    a transition whose source and target are in two different regions of one orthogonal
//                  state (the draft's id and wording: "transition targets a state in a different
//                  orthogonal region without fork"). UML 2.5.1 14.2.3.7: a fork splits a transition
//                  into transitions that end on vertices in orthogonal regions, and 14.2.3.9.4 keeps
//                  the transitions fired together in mutually orthogonal regions; a plain transition
//                  from region a into region b would have to exit the orthogonal state's other regions
//                  and re-enter them, which is neither. Error, not Warning: Build throws on it too, and
//                  fork is later work. Reported at the transition.
//   SM026 Error    a feature 060-010 does not combine with orthogonal regions yet, in a machine that
//                  has an orthogonal state: history pseudostates, choice and junction, doActivity and
//                  fault rows, submachine states, entry and exit points (or use as a submachine).
//                  The model is legal UML. The orthogonal emitter does not generate those parts.
//                  See 060-010 Results for the reasons. SM025 set
//                  the precedent for a scope diagnostic.
// Task 008, refusals and pair exhaustiveness, descriptors in refusal-diagnostics.cs (decisions in TimeWarp.Ramani's
// state-machine-builder.exhaustive.cs and state-builder.refusals.cs; reported by
// machine-interpreter.refusals.cs, one diagnostic per state listing its undecided signal types):
//   SM027 Error    the machine is `.Exhaustive()` and a state decides no transition, deferral or refusal
//                  for a signal type of the machine's signal universe (on the state or a container).
//   SM028 Warning  the same condition without `.Exhaustive()`. Legal UML: the signal is ignored
//                  (14.2.3.9.1). Warning, not Info, because an ignored pair may be a forgotten one; a
//                  host that relies on discards sets dotnet_diagnostic.SM028.severity = none.
//   SM029 Info     a RefuseOthers in an exhaustive machine: it decides every remaining pair of its
//                  state with one generic reason, so a forgotten pair there is hidden (like a C# switch
//                  default arm, an accepted trade).
//   SM030 Warning  a `.Refuse<T>()` behind an unguarded transition (or an Else) of the same state on T or
//                  a supertype of T: the transition is tried first, so the refusal never takes effect.
// Task 012, the machine-wide RefuseOthers (decisions in TimeWarp.Ramani's state-machine-builder.refusals.cs):
//   SM029 Info     also reported once for a machine-wide RefuseOthers in an exhaustive machine, saying the
//                  proof is supplied by that fallback, not by per-state decisions.
//   SM031 Warning  a machine-wide RefuseOthers beside an OnUnhandled implementation: the hook can never
//                  run. Reported at the hook (the code to delete) by the locator, which has the type symbol.
// A machine with any Error is not emitted, so the author sees the diagnostic, not follow-on
// compiler errors in generated code.
//
// UnknownConnectionPointDiagnosticDescriptor:
// Submachines. SM017 and SM021 are errors (the generated code would call members the
// submachine does not have, or nest without end); SM018 is a warning, as the draft planned: an unbound
// exit point is legal until the submachine reaches it, and then the step throws. SM025 marks what
// does not support inside a submachine or around a submachine state yet.
//
// CrossRegionTransitionDiagnosticDescriptor:
// Orthogonal regions (see Design).
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class RamaniDiagnostics
{
  private const string Category = "TimeWarp.Ramani";

  public static readonly DiagnosticDescriptor UnreachableStateDiagnosticDescriptor = new
  (
    id: "SM001",
    title: "State is not reachable from the initial state",
    messageFormat: "Machine '{0}': state '{1}' is not reachable from the initial state; only Restore can enter it",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DuplicateTransitionDiagnosticDescriptor = new
  (
    id: "SM002",
    title: "Duplicate transition",
    messageFormat: "Machine '{0}': state '{1}' already has a transition on {2} (to '{3}'); this one targets '{4}'",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor NondeterministicTransitionDiagnosticDescriptor = new
  (
    id: "SM003",
    title: "Nondeterministic transition",
    messageFormat: "Machine '{0}': {1} {2}; which transition fires would be arbitrary (UML 2.5.1 14.2.3.9.3, 14.2.3.9.4). {3}.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor NoInitialStateDiagnosticDescriptor = new
  (
    id: "SM004",
    title: "Region has no initial pseudostate",
    messageFormat: "Machine '{0}': {1} has no initial pseudostate; call .Initial(state) (UML 2.5.1 14.2.3.2 default activation)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor InitialWithGuardOrTriggerDiagnosticDescriptor = new
  (
    id: "SM005",
    title: "Initial transition has a guard or trigger",
    messageFormat: "Machine '{0}': the initial transition cannot have a {1} ('{2}'); it fires unconditionally on default activation " +
      "(UML 2.5.1 14.5.6.7 outgoing_from_initial). Guard a transition out of the initial state, or route through a junction.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor NonExhaustiveBranchDiagnosticDescriptor = new
  (
    id: "SM006",
    title: "Choice or junction without Else",
    messageFormat: "Machine '{0}': {1} '{2}' has no .Else(state) and its guards are not provably exhaustive; {3} (UML 2.5.1 14.2.3.7)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor HistoryOutsideCompositeDiagnosticDescriptor = new
  (
    id: "SM007",
    title: "History pseudostate outside a composite state",
    messageFormat: "Machine '{0}': a history pseudostate is declared in {1}; a history Pseudostate can only be defined for composite States (UML 2.5.1 14.2.3.7)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor HistoryWithoutDefaultDiagnosticDescriptor = new
  (
    id: "SM008",
    title: "History pseudostate has no default transition",
    messageFormat: "Machine '{0}': the {1} history of '{2}' has no default; on the first history entry, or after a final substate, " +
      "default entry enters '{3}' (UML 2.5.1 14.2.3.4.5). Pass @default: to name the state to resume in.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor ImpureGuardDiagnosticDescriptor = new
  (
    id: "SM013",
    title: "Guard is not a static method or non-capturing lambda",
    messageFormat: "Machine '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DeadDeferralDiagnosticDescriptor = new
  (
    id: "SM014",
    title: "Deferred signal is always handled by a transition",
    messageFormat: "Machine '{0}': state '{1}' defers {2} but handles {4} with {3}, which is always enabled, so the deferral never takes effect " +
      "(UML 2.5.1 14.2.3.4.4: a transition from the deferring State overrides the deferral). Guard the transition or remove .Defer.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor CompletionWithTriggerDiagnosticDescriptor = new
  (
    id: "SM015",
    title: "Completion transition declares a trigger",
    messageFormat: "Machine '{0}': a completion transition cannot have a trigger ('{1}'); it is enabled by its state's completion event " +
      "(UML 2.5.1 14.2.3.8.3). Use .On<TSignal>() for a triggered transition, and a guard that reads only the context.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor CompletionNeverFiresDiagnosticDescriptor = new
  (
    id: "SM016",
    title: "Completion transition from a state that cannot complete",
    messageFormat: "Machine '{0}': state '{1}' has a completion transition, but its region has no final state, so the state never completes " +
      "(UML 2.5.1 14.2.3.8.3, 14.2.3.6). Add a .Final(state) to its region or remove the completion transition.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor InvariantOnPseudostateOrFinalDiagnosticDescriptor = new
  (
    id: "SM019",
    title: "Invariant on a pseudostate or final state",
    messageFormat: "Machine '{0}': an invariant is attached to {1}; only a State that is not final owns state invariants (UML 2.5.1 14.5.9, 14.5.2.5)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor ImpureInvariantDiagnosticDescriptor = new
  (
    id: "SM020",
    title: "Invariant is not a static method or non-capturing lambda",
    messageFormat: "Machine '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DeadEndStateDiagnosticDescriptor = new
  (
    id: "SM010",
    title: "Non-final state has no outgoing transitions",
    messageFormat: "Machine '{0}': state '{1}' is not final and has no outgoing transitions; once entered, every signal is discarded",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnreadableChainDiagnosticDescriptor = new
  (
    id: "SM012",
    title: "Unrecognized call or argument in the machine chain",
    messageFormat: "Machine chain: {0}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor NotGeneratedDiagnosticDescriptor = new
  (
    id: "SM022",
    title: "Machine chain does not generate a machine type",
    messageFormat: "No machine code is generated for this chain: {0}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor IllFormedMachineDiagnosticDescriptor = new
  (
    id: "SM023",
    title: "Machine chain breaks a rule that Build() enforces",
    messageFormat: "Machine '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor FaultNeverRaisedDiagnosticDescriptor = new
  (
    id: "SM024",
    title: "Fault transition on a state without a doActivity",
    messageFormat: "Machine '{0}': state '{1}' has a .OnFault() transition, but neither it nor any state inside it has a doActivity (.Do), " +
      "so no fault can reach it. Add the .Do(...) or remove the fault transition.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor ViolationNeverRaisedDiagnosticDescriptor = new
  (
    id: "SM032",
    title: "Violation transition on a state without an invariant",
    messageFormat: "Machine '{0}': state '{1}' has a violation transition, but neither it nor any state inside it declares an invariant. " +
      "Add .Invariant(...) or remove the violation transition.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnknownConnectionPointDiagnosticDescriptor = new
  (
    id: "SM017",
    title: "Unknown entry or exit point",
    messageFormat: "Machine '{0}': {1} (UML 2.5.1 14.5.9.8 entry_or_exit: a connection point reference names an entry or exit point of the submachine)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnboundExitPointDiagnosticDescriptor = new
  (
    id: "SM018",
    title: "Submachine exit point has no ViaExit binding",
    messageFormat: "Machine '{0}': submachine state '{1}' has no .ViaExit(\"{2}\", ...) for exit point '{2}' of '{3}'; when the submachine leaves " +
      "through it the step throws, because the transition has nowhere to go (UML 2.5.1 14.2.3.7 exitPoint)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor SubmachineRecursionDiagnosticDescriptor = new
  (
    id: "SM021",
    title: "Submachine recursion",
    messageFormat: "Machine '{0}': submachine state '{1}' makes the machine its own submachine ({2}); the active configuration would nest without end",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor SubmachineScopeDiagnosticDescriptor = new
  (
    id: "SM025",
    title: "Feature not supported with submachines yet",
    messageFormat: "Machine '{0}': {1} (060-009 scope)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor CrossRegionTransitionDiagnosticDescriptor = new
  (
    id: "SM011",
    title: "Transition into another orthogonal region without fork",
    messageFormat: "Machine '{0}': the transition from '{1}' on {2} targets '{3}' in region '{4}' of orthogonal state '{5}', but its source is in region '{6}'; a transition into another orthogonal region needs a fork pseudostate (UML 2.5.1 14.2.3.7), which Ramani does not support yet",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor OrthogonalScopeDiagnosticDescriptor = new
  (
    id: "SM026",
    title: "Feature not supported with orthogonal regions yet",
    messageFormat: "Machine '{0}': {1} (060-010 scope)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  private static readonly ImmutableDictionary<string, DiagnosticDescriptor> ById = new[]
  {
    RefusalDiagnostics.UndecidedPairInExhaustiveMachineDiagnosticDescriptor,
    RefusalDiagnostics.UndecidedPairDiagnosticDescriptor,
    RefusalDiagnostics.RefuseOthersWeakensProofDiagnosticDescriptor,
    RefusalDiagnostics.DeadRefusalDiagnosticDescriptor,
    RefusalDiagnostics.DeadOnUnhandledDiagnosticDescriptor,
    CrossRegionTransitionDiagnosticDescriptor,
    OrthogonalScopeDiagnosticDescriptor,
    UnknownConnectionPointDiagnosticDescriptor,
    UnboundExitPointDiagnosticDescriptor,
    SubmachineRecursionDiagnosticDescriptor,
    SubmachineScopeDiagnosticDescriptor,
    FaultNeverRaisedDiagnosticDescriptor,
    ViolationNeverRaisedDiagnosticDescriptor,
    UnreachableStateDiagnosticDescriptor,
    DuplicateTransitionDiagnosticDescriptor,
    NondeterministicTransitionDiagnosticDescriptor,
    NoInitialStateDiagnosticDescriptor,
    InitialWithGuardOrTriggerDiagnosticDescriptor,
    NonExhaustiveBranchDiagnosticDescriptor,
    HistoryOutsideCompositeDiagnosticDescriptor,
    HistoryWithoutDefaultDiagnosticDescriptor,
    DeadEndStateDiagnosticDescriptor,
    UnreadableChainDiagnosticDescriptor,
    ImpureGuardDiagnosticDescriptor,
    DeadDeferralDiagnosticDescriptor,
    CompletionWithTriggerDiagnosticDescriptor,
    CompletionNeverFiresDiagnosticDescriptor,
    InvariantOnPseudostateOrFinalDiagnosticDescriptor,
    ImpureInvariantDiagnosticDescriptor,
    NotGeneratedDiagnosticDescriptor,
    IllFormedMachineDiagnosticDescriptor,
  }.ToImmutableDictionary(static diagnosticDescriptor => diagnosticDescriptor.Id, StringComparer.Ordinal);

  public static DiagnosticSeverity SeverityOf(DiagnosticInfo diagnosticInfo) => ById[diagnosticInfo.Id].DefaultSeverity;

  public static Diagnostic Create(DiagnosticInfo diagnosticInfo, Compilation compilation) =>
    Diagnostic.Create(ById[diagnosticInfo.Id], diagnosticInfo.LocationInfo.ToLocation(compilation), diagnosticInfo.MessageArgumentsEquatableArray.Cast<object?>().ToArray());
}
