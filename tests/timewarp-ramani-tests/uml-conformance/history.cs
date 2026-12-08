#region Purpose
// UML 2.5.1 conformance for history pseudostates: shallow and deep history entry and their
// default transitions (14.2.3.4.5, 14.2.3.7), where history is recorded, the Region and Pseudostate
// constraints (14.5.8.6, 14.5.6.7), and history slots in a stored configuration (060-005 restore).
// One test per normative rule, named after it.
#endregion

#region Design
// Shallow_history_entry_Should_RestoreTheDirectSubstateByDefaultEntry:
// UML 2.5.1 14.2.3.4.5 Shallow history entry: "the active substate becomes the substate that was
// most recently active prior to this entry" and that substate is entered by default entry, so its
// own substates are not restored (A2 was active under A; A is re-entered at A1).
//
// Shallow_history_first_entry_Should_TakeTheDefaultHistoryTransition:
// UML 2.5.1 14.2.3.4.5: on "the first entry into this State", the default shallow history
// Transition is taken (Outer's default is B).
//
// Shallow_history_after_a_FinalState_Should_TakeTheDefaultHistoryTransition:
// UML 2.5.1 14.2.3.4.5: when "the most recently active substate is the FinalState", the default
// history Transition is taken instead of restoring it.
//
// Deep_history_entry_Should_RestoreTheWholeConfiguration:
// UML 2.5.1 14.2.3.4.5 Deep history entry: "the rule is applied recursively to all levels in the
// active state configuration below this one": Deep, D1 and D1b are re-entered, outermost first.
//
// Deep_history_without_default_Should_UseDefaultEntryOnFirstEntry:
// UML 2.5.1 14.2.3.4.5: with no default history Transition and nothing remembered, "default State
// entry is applied" (Deep's initial D1, then D1's initial D1a).
//
// Deep_history_after_a_nested_FinalState_Should_GiveThatLevelDefaultEntry:
// UML 2.5.1 14.2.3.4.5, the deep rule "applied recursively": the remembered leaf D1Done is a
// FinalState of D1's region, so Deep and D1 are restored and D1 gets default entry.
//
// History_Should_BeRecordedWhenTheCompositeIsExited:
// UML 2.5.1 14.2.3.7: history "represents the most recent active" configuration of its Region, so
// it is recorded when the composite is exited (slot written on exit; a transition inside it does
// not change the slot).
//
// History_slots_Should_RoundTripThroughASnapshot:
// Journal requirement: the history slots are part of the stored configuration, and a
// restored machine resumes from them (the review loop's resume after Stop).
//
// Restore_Should_RefuseConfigurationsAndSlotsThatDoNotFitTheHierarchy:
// Restore refuses, before any change, a configuration that is not a chain of child states ending in
// a simple or final state, and a history slot that does not fit the definition.
//
// History_only_in_a_composite_State_Should_BeRefusedOnASimpleState:
// UML 2.5.1 14.2.3.7: "A shallowHistory [deepHistory] Pseudostate can only be defined for composite
// States".
//
// Region_history_vertex_Should_RejectASecondHistory:
// UML 2.5.1 14.5.8.6 deep_history_vertex / shallow_history_vertex: at most one history Vertex of a
// kind per Region. Ramani allows one of either kind (StateBuilder Design).
//
// Pseudostate_history_vertices_Should_HaveOneDefaultTransitionIntoTheComposite:
// UML 2.5.1 14.5.6.7 history_vertices: a history Vertex has at most one outgoing Transition, the
// default history transition, and 14.2.3.7: it targets a state inside the composite.
//
// Transition_into_history_Should_RequireTheCompositeToDeclareOne:
// UML 2.5.1 14.5.11.8 transition_vertices: a transition into a history targets a history
// pseudostate of this machine, so the composite must declare one.
//
// Transition_into_history_Should_TargetTheHistoryPseudostateInTheModel:
// The history entry runs the entry Behaviors "with all the semantics of entering a State"
// (14.2.3.4.5): GoToHistory into the transition's own model is the history pseudostate.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class History_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<History_Given_>();

  private static (NestLogMachine Machine, NestLog Log) Started()
  {
    NestLogMachine machine = new();
    NestLog log = new();
    machine.Start(log);
    return (machine, log);
  }

  private static (NestLogMachine Machine, NestLog Log) RestoredAtOut()
  {
    NestLogMachine machine = new();
    NestLog log = new();
    machine.Restore(Nest.Out, log);
    return (machine, log);
  }

  private static void Send(NestLogMachine machine, NestLog log, ISignal signal, string[] configuration, string[] entries)
  {
    log.Entries.Clear();
    machine.Send(signal);
    machine.Configuration.ActiveStates.ShouldBe(configuration);
    log.Entries.ShouldBe(entries);
  }

  public static async Task Shallow_history_entry_Should_RestoreTheDirectSubstateByDefaultEntry()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestNext());
    machine.Send(new NestLeave());

    Send(machine, log, new NestBack(), ["Outer", "A", "A1"], ["exit Out", "enter Outer", "enter A", "enter A1"]);
    await Task.CompletedTask;
  }

  public static async Task Shallow_history_first_entry_Should_TakeTheDefaultHistoryTransition()
  {
    (NestLogMachine machine, NestLog log) = RestoredAtOut();

    Send(machine, log, new NestBack(), ["Outer", "B"], ["exit Out", "enter Outer", "enter B"]);
    await Task.CompletedTask;
  }

  public static async Task Shallow_history_after_a_FinalState_Should_TakeTheDefaultHistoryTransition()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestReset());
    machine.Send(new NestOver());
    machine.Send(new NestNext());
    machine.Configuration.ActiveStates.ShouldBe(["Outer", "OuterDone"]);
    machine.Send(new NestLeave());

    Send(machine, log, new NestBack(), ["Outer", "B"], ["exit Out", "enter Outer", "enter B"]);
    await Task.CompletedTask;
  }

  public static async Task Deep_history_entry_Should_RestoreTheWholeConfiguration()
  {
    (NestLogMachine machine, NestLog log) = RestoredAtOut();
    machine.Send(new NestGoDeep());
    machine.Send(new NestNext());
    machine.Send(new NestLeave());

    Send(machine, log, new NestBackDeep(), ["Deep", "D1", "D1b"], ["exit Out", "enter Deep", "enter D1", "enter D1b"]);
    await Task.CompletedTask;
  }

  public static async Task Deep_history_without_default_Should_UseDefaultEntryOnFirstEntry()
  {
    (NestLogMachine machine, NestLog log) = RestoredAtOut();

    Send(machine, log, new NestBackDeep(), ["Deep", "D1", "D1a"], ["exit Out", "enter Deep", "enter D1", "enter D1a"]);
    await Task.CompletedTask;
  }

  public static async Task Deep_history_after_a_nested_FinalState_Should_GiveThatLevelDefaultEntry()
  {
    (NestLogMachine machine, NestLog log) = RestoredAtOut();
    machine.Send(new NestGoDeep());
    machine.Send(new NestNext());
    machine.Send(new NestNext());
    machine.Configuration.ActiveStates.ShouldBe(["Deep", "D1", "D1Done"]);
    machine.Send(new NestLeave());

    Send(machine, log, new NestBackDeep(), ["Deep", "D1", "D1a"], ["exit Out", "enter Deep", "enter D1", "enter D1a"]);
    await Task.CompletedTask;
  }

  public static async Task History_Should_BeRecordedWhenTheCompositeIsExited()
  {
    (NestLogMachine machine, _) = Started();
    machine.Send(new NestNext());
    machine.Configuration.History.ShouldBeEmpty();

    machine.Send(new NestLeave());

    machine.Configuration.History.ShouldBe([new MachineHistorySlot("Outer", ["A"])]);
    await Task.CompletedTask;
  }

  public static async Task History_slots_Should_RoundTripThroughASnapshot()
  {
    (NestLogMachine first, _) = RestoredAtOut();
    first.Send(new NestGoDeep());
    first.Send(new NestNext());
    first.Send(new NestLeave());
    MachineSnapshot snapshot = new(NestLogMachine.DefinitionHash, first.Configuration);
    snapshot.Configuration.History.ShouldBe([new MachineHistorySlot("Deep", ["D1", "D1b"])]);

    NestLogMachine machine = new();
    NestLog log = new();
    machine.Restore(snapshot, log);

    machine.Configuration.ShouldBe(snapshot.Configuration);
    Send(machine, log, new NestBackDeep(), ["Deep", "D1", "D1b"], ["exit Out", "enter Deep", "enter D1", "enter D1b"]);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseConfigurationsAndSlotsThatDoNotFitTheHierarchy()
  {
    string hash = NestLogMachine.DefinitionHash;
    MachineConfiguration[] invalid =
    [
      new(["A", "A1"]),
      new(["Outer", "A2"]),
      new(["Outer", "A"]),
      new(["Out"], [new MachineHistorySlot("Out", ["A"])]),
      new(["Out"], [new MachineHistorySlot("Outer", ["A", "A1"])]),
      new(["Out"], [new MachineHistorySlot("Outer", ["D1"])]),
      new(["Out"], [new MachineHistorySlot("Deep", ["D1"])]),
      new(["Out"], [new MachineHistorySlot("Outer", ["A"]), new MachineHistorySlot("Outer", ["B"])]),
    ];

    foreach (MachineConfiguration configuration in invalid)
    {
      NestLogMachine machine = new();
      Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(new MachineSnapshot(hash, configuration), new NestLog()));
      machine.IsStarted.ShouldBeFalse();
    }

    await Task.CompletedTask;
  }

  public static async Task History_only_in_a_composite_State_Should_BeRefusedOnASimpleState()
  {
    StateMachineBuilder<Nest, NestLog> builder = Machine.Named<Nest, NestLog>("simple-history")
      .Initial(Nest.Out)
      .State(Nest.Out, static x => x.History(HistoryKind.Deep));

    Should.Throw<InvalidOperationException>(builder.Build).Message.ShouldContain("only be defined for composite States");
    await Task.CompletedTask;
  }

  public static async Task Region_history_vertex_Should_RejectASecondHistory()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<Nest, NestLog>("two-histories").State(Nest.Outer, static o => o.History(HistoryKind.Deep).History(HistoryKind.Shallow))
    ).Message.ShouldContain("14.5.8.6");
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_history_vertices_Should_HaveOneDefaultTransitionIntoTheComposite()
  {
    Region top = NestLogMachine.Definition().Regions[0];
    Region outer = top.Subvertices.OfType<State>().Single(static s => s.Name == "Outer").Regions[0];
    Region deep = top.Subvertices.OfType<State>().Single(static s => s.Name == "Deep").Regions[0];

    Pseudostate shallow = outer.History.ShouldNotBeNull();
    shallow.Kind.ShouldBe(PseudostateKind.ShallowHistory);
    outer.Outgoing(shallow).ShouldHaveSingleItem().Target.Name.ShouldBe("B");
    deep.History.ShouldNotBeNull().Kind.ShouldBe(PseudostateKind.DeepHistory);
    deep.Outgoing(deep.History).ShouldBeEmpty();

    StateMachineBuilder<Nest, NestLog> outside = Machine.Named<Nest, NestLog>("outside-default")
      .Initial(Nest.Outer)
      .State(Nest.Outer, static o => o.Initial(Nest.A).History(HistoryKind.Shallow, @default: Nest.Out).State(Nest.A, static _ => { }))
      .State(Nest.Out, static _ => { });
    Should.Throw<InvalidOperationException>(outside.Build).Message.ShouldContain("14.2.3.7");
    await Task.CompletedTask;
  }

  public static async Task Transition_into_history_Should_RequireTheCompositeToDeclareOne()
  {
    StateMachineBuilder<Nest, NestLog> builder = Machine.Named<Nest, NestLog>("no-history")
      .Initial(Nest.Out)
      .State(Nest.Out, static x => x.On<NestBack>().GoToHistory(Nest.Outer).Done())
      .State(Nest.Outer, static o => o.Initial(Nest.A).State(Nest.A, static _ => { }));

    Should.Throw<InvalidOperationException>(builder.Build).Message.ShouldContain("history");
    await Task.CompletedTask;
  }

  public static async Task Transition_into_history_Should_TargetTheHistoryPseudostateInTheModel()
  {
    Region top = NestLogMachine.Definition().Regions[0];
    State @out = top.Subvertices.OfType<State>().Single(static s => s.Name == "Out");
    Region outer = top.Subvertices.OfType<State>().Single(static s => s.Name == "Outer").Regions[0];

    Transition back = top.Outgoing(@out).Single(static t => t.Triggers[0].SignalType == typeof(NestBack));
    back.Target.ShouldBeSameAs(outer.History);
    back.Kind.ShouldBe(TransitionKind.External);
    await Task.CompletedTask;
  }
}
