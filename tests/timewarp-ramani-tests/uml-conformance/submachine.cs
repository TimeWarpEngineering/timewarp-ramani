#region Purpose
// UML 2.5.1 conformance: submachine states (14.2.3.4.7), connection point references (14.2.3.5) and
// entry and exit points (14.2.3.7), on HostLogMachine and InnerLogMachine.
#endregion
#region Design
// One test per normative rule, named after the rule, citing the sub-clause. Ramani decisions (one
// instance per submachine state, fail fast on overlapping bindings, an exit point reached by a machine
// that does not run as a submachine) are marked "Ramani". The builder-side constraints (14.5.9.8,
// 14.5.11.8, 7.8.10) are in builder/state-machine-builder.submachine.cs.
//
// DefaultEntry_Should_EnterTheSubmachineByItsInitialTransition:
// 14.2.3.4.7: a submachine State entered by a transition that ends on the State itself (no
// ConnectionPointReference) enters its submachine by default entry, its initial transition.
//
// EntryPoint_Should_EnterItsTargetThroughItsContainers:
// 14.2.3.7 entryPoint, 14.2.3.5: entering through an entry point ConnectionPointReference takes the
// entry point's one outgoing transition. Its target InB2 is nested, so InB is entered first and InB's
// default entry (InB1) is not taken (14.2.3.4.5 explicit entry).
//
// SubmachineStateEntry_Should_RunBeforeTheSubmachineIsEntered:
// 14.2.3.4.7: a submachine State is semantically equivalent to a composite State whose Regions are the
// submachine's, so its entry Behavior runs before any state of the submachine is entered (14.2.3.4.5).
//
// Signal_Should_ReachTheSubmachineFirst:
// 14.2.3.4.7 with 14.2.3.9.4: the submachine's states are nested in the submachine State, so their
// transitions have priority over the submachine State's own: InA's internal SubShared row wins.
//
// NotHandled_Should_FallThroughToTheSubmachineStateTransitions:
// 14.2.3.9.4: with no enabled transition inside the submachine, the submachine State's own transition
// on the signal is taken (Ramani: the submachine answers NotHandled and dispatch falls through).
//
// ExitingTheSubmachineState_Should_ExitTheSubmachineStatesInnermostFirst:
// 14.2.3.4.6: exiting a State exits its active substates first, innermost first; for a submachine
// State those are the submachine's states, then the submachine State's exit Behavior runs.
//
// ExitPoint_Should_ExitTheSubmachineStateAndTakeTheBoundTransition:
// 14.2.3.7 exitPoint, 14.2.3.5: entering an exit point exits the submachine State, then the Transition
// from the exit point's ConnectionPointReference is taken: inner exit, the effect into the exit
// point, the submachine State's exit, the bound transition's effect, the target's entry.
//
// ExitPointFromANestedState_Should_ExitInnermostFirst:
// 14.2.3.7 exitPoint: the exit point is reached from a nested state; every active state of the
// submachine is exited, innermost first, before the submachine State.
//
// ExitPointWithNoEnabledBinding_Should_Throw:
// Ramani: the bindings of one exit point are a group like the transitions of one state on one trigger;
// when none is enabled the compound transition has nowhere to go and the step throws.
//
// SubmachineFinalState_Should_CompleteTheSubmachineState:
// 14.2.3.4.7, 14.2.3.8.3: a submachine State completes when its submachine reaches a FinalState of its
// top Region (as a composite State does when its Regions do), so its completion transition fires.
//
// SubmachineState_Should_NotCompleteOnEntry:
// 14.2.3.8.3: a simple State completes on entry, a composite when its Regions are final. A submachine
// State is not simple (14.2.3.4.1), so entering it does not fire its completion transition.
//
// ContainerTransition_Should_ExitTheSubmachineFirst:
// 14.2.3.4.6 with 14.2.3.9.4: a transition of a composite State that contains a submachine State exits
// the submachine's states, then the submachine State, then the composite.
//
// SecondSubmachineStateOfOneMachine_Should_HoldItsOwnInstance:
// Ramani (060-009 decision): each submachine State holds its own instance of the submachine, so a
// second submachine State of the same machine starts from its own entry, whatever the first did.
//
// Configuration_Should_IncludeTheSubmachineConfiguration:
// 14.2.3.1, 14.2.3.4.7: the active state configuration includes the submachine's active states.
//
// SignalFromASubmachineBehavior_Should_WaitForTheStep:
// 14.2.3.9.1 run-to-completion: a signal a submachine behavior sends to the containing machine waits
// until the current step completes, then reaches the submachine first.
//
// ExitPointOfAMachineStartedOnItsOwn_Should_ThrowBeforeAnyExit:
// 14.2.3.7 exitPoint: an exit point is a way out of a submachine State. Ramani: a machine started on
// its own has no submachine State to leave, so reaching an exit point throws before anything is exited.
//
// Restore_Should_RebuildANestedSubmachineWithoutEnteringIt:
// 14.2.3.4.5 (060-005 restore): a configuration whose submachine State is nested in a composite is
// restored with the submachine's configuration; no behavior runs, and the next signal reaches the
// restored submachine first.
//
// RestoreByState_Should_RefuseASubmachineState:
// Restore(state, context) cannot restore a submachine State: it has no submachine configuration.
//
// MachineStartedOnItsOwn_Should_TakeSignals:
// Ramani: while a machine runs as a submachine it has no event pool of its own; a signal goes to the
// containing machine. Started on its own, the same machine takes signals as usual.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Submachine_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Submachine_Given_>();

  private static readonly string[] Hosting = ["Hosting"];

  private static (HostLogMachine Machine, SubCtx Context) Started(bool useDeep = false)
  {
    HostLogMachine machine = new();
    SubCtx context = new() { UseDeep = useDeep };
    context.Raise = signal => machine.Send(signal);
    machine.Start(context);
    return (machine, context);
  }

  private static (HostLogMachine Machine, SubCtx Context) InHosting(bool useDeep = false)
  {
    (HostLogMachine machine, SubCtx context) = Started(useDeep);
    machine.Send(new SubGo());
    return (machine, context);
  }

  private static MachineConfiguration HostingIn(params string[] inner) =>
    new(Hosting, submachines: [new MachineSubmachineSlot("Hosting", new MachineConfiguration(inner))]);

  private static void Send(HostLogMachine machine, SubCtx context, ISignal signal)
  {
    context.Log.Clear();
    machine.Send(signal);
  }

  public static async Task DefaultEntry_Should_EnterTheSubmachineByItsInitialTransition()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();

    context.Log.ShouldBe(["entry Hosting", "entry InA"]);
    machine.Configuration.ShouldBe(HostingIn("InA"));
    await Task.CompletedTask;
  }

  public static async Task EntryPoint_Should_EnterItsTargetThroughItsContainers()
  {
    (HostLogMachine machine, SubCtx context) = InHosting(useDeep: true);

    context.Log.ShouldBe(["entry Hosting", "entry InB", "entry InB2"]);
    machine.Configuration.ShouldBe(HostingIn("InB", "InB2"));
    await Task.CompletedTask;
  }

  public static async Task SubmachineStateEntry_Should_RunBeforeTheSubmachineIsEntered()
  {
    (_, SubCtx context) = InHosting();

    context.Log.IndexOf("entry Hosting").ShouldBeLessThan(context.Log.IndexOf("entry InA"));
    await Task.CompletedTask;
  }

  public static async Task Signal_Should_ReachTheSubmachineFirst()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();

    Send(machine, context, new SubShared());

    context.Log.ShouldBe(["inner SubShared"]);
    machine.Configuration.ShouldBe(HostingIn("InA"));
    await Task.CompletedTask;
  }

  public static async Task NotHandled_Should_FallThroughToTheSubmachineStateTransitions()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();
    machine.Send(new SubGo());

    Send(machine, context, new SubShared());

    context.Log.ShouldBe(["exit InB1", "exit InB", "exit Hosting", "host SubShared", "entry Other"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Other"]));
    await Task.CompletedTask;
  }

  public static async Task ExitingTheSubmachineState_Should_ExitTheSubmachineStatesInnermostFirst()
  {
    (HostLogMachine machine, SubCtx context) = InHosting(useDeep: true);

    Send(machine, context, new SubStop());

    context.Log.ShouldBe(["exit InB2", "exit InB", "exit Hosting", "entry Other"]);
    await Task.CompletedTask;
  }

  public static async Task ExitPoint_Should_ExitTheSubmachineStateAndTakeTheBoundTransition()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();

    Send(machine, context, new SubLeave());

    context.Log.ShouldBe(["exit InA", "effect to out", "exit Hosting", "effect from out", "entry Other"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Other"]));
    await Task.CompletedTask;
  }

  public static async Task ExitPointFromANestedState_Should_ExitInnermostFirst()
  {
    (HostLogMachine machine, SubCtx context) = InHosting(useDeep: true);

    Send(machine, context, new SubLeave());

    context.Log.ShouldBe(["exit InB2", "exit InB", "exit Hosting", "effect from out", "entry Other"]);
    await Task.CompletedTask;
  }

  public static async Task ExitPointWithNoEnabledBinding_Should_Throw()
  {
    (HostLogMachine machine, _) = InHosting();

    Should.Throw<InvalidOperationException>(() => machine.Send(new SubSpare()))
      .Message.ShouldContain("left through exit point 'spare', but no transition bound to it with .ViaExit is enabled");
    await Task.CompletedTask;
  }

  public static async Task SubmachineFinalState_Should_CompleteTheSubmachineState()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();

    Send(machine, context, new SubFinish());

    context.Log.ShouldBe(["exit InA", "exit Hosting", "Hosting completed"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Finished"]));
    machine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task SubmachineState_Should_NotCompleteOnEntry()
  {
    (HostLogMachine machine, _) = InHosting();

    machine.State.ShouldBe(HostState.Hosting);
    machine.IsCompleted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task ContainerTransition_Should_ExitTheSubmachineFirst()
  {
    (HostLogMachine machine, SubCtx context) = Started();
    Send(machine, context, new SubStop());
    context.Log.ShouldBe(["entry Box", "entry Nested", "entry InA"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Box", "Nested"], submachines: [new MachineSubmachineSlot("Nested", new MachineConfiguration(["InA"]))]));

    Send(machine, context, new SubStop());

    context.Log.ShouldBe(["exit InA", "exit Nested", "exit Box", "entry Other"]);
    await Task.CompletedTask;
  }

  public static async Task SecondSubmachineStateOfOneMachine_Should_HoldItsOwnInstance()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();
    machine.Send(new SubGo());
    machine.Configuration.ShouldBe(HostingIn("InB", "InB1"));
    machine.Send(new SubStop());

    Send(machine, context, new SubStop());

    machine.Configuration.Submachines.ShouldNotBeNull().ShouldHaveSingleItem()
      .ShouldBe(new MachineSubmachineSlot("Nested", new MachineConfiguration(["InA"])));
    await Task.CompletedTask;
  }

  public static async Task Configuration_Should_IncludeTheSubmachineConfiguration()
  {
    (HostLogMachine machine, _) = InHosting(useDeep: true);

    MachineConfiguration configuration = machine.Configuration;

    configuration.ActiveStates.ShouldBe(Hosting);
    MachineSubmachineSlot slot = configuration.Submachines.ShouldNotBeNull().ShouldHaveSingleItem();
    slot.State.ShouldBe("Hosting");
    slot.Configuration.ActiveStates.ShouldBe(["InB", "InB2"]);
    await Task.CompletedTask;
  }

  public static async Task SignalFromASubmachineBehavior_Should_WaitForTheStep()
  {
    (HostLogMachine machine, SubCtx context) = InHosting();

    Send(machine, context, new SubPing());

    context.Log.ShouldBe(["exit InA", "entry InB", "entry InB1"]);
    machine.Configuration.ShouldBe(HostingIn("InB", "InB1"));
    await Task.CompletedTask;
  }

  public static async Task ExitPointOfAMachineStartedOnItsOwn_Should_ThrowBeforeAnyExit()
  {
    InnerLogMachine machine = new();
    SubCtx context = new();
    machine.Start(context);
    context.Log.Clear();

    Should.Throw<InvalidOperationException>(() => machine.Send(new SubLeave())).Message.ShouldContain("does not run as a submachine");

    context.Log.ShouldBeEmpty();
    machine.State.ShouldBe(InnerState.InA);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RebuildANestedSubmachineWithoutEnteringIt()
  {
    MachineConfiguration configuration = new
    (
      ["Box", "Nested"],
      submachines: [new MachineSubmachineSlot("Nested", new MachineConfiguration(["InB", "InB2"]))]
    );
    HostLogMachine machine = new();
    SubCtx context = new();

    machine.Restore(new MachineSnapshot(HostLogMachine.DefinitionHash, configuration), context);

    machine.Configuration.ShouldBe(configuration);
    context.Log.ShouldBeEmpty();
    machine.Send(new SubLeave());
    context.Log.ShouldBe(["exit InB2", "exit InB", "exit Nested", "exit Box"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Idle"]));
    await Task.CompletedTask;
  }

  public static async Task RestoreByState_Should_RefuseASubmachineState()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => new HostLogMachine().Restore(HostState.Hosting, new SubCtx()))
      .Message.ShouldContain("Restore(snapshot, context)");
    await Task.CompletedTask;
  }

  public static async Task MachineStartedOnItsOwn_Should_TakeSignals()
  {
    InnerLogMachine machine = new();
    SubCtx context = new();
    machine.Start(context);

    machine.Send(new SubGo());

    machine.IsSubmachine.ShouldBeFalse();
    machine.Configuration.ActiveStates.ShouldBe(["InB", "InB1"]);
    await Task.CompletedTask;
  }
}
