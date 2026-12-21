#region Purpose
// Run-time builder tests for 060-008 (doActivity and fault transitions): the rules Build/Done enforce
// with InvalidOperationException, and how Build lowers `.Do(...)` and `.OnFault<T>()` into the UML
// object model (State.DoActivityDelegate, Transitions on DoActivityFaulted with FaultType).
#endregion
#region Design
// Same shape as state-machine-builder.phase4.cs: chains in a non-partial class, assigned to variables
// before Build(), so no machine type is generated. Types are local to this file (Do8 prefix).
#endregion

namespace RamaniBuilderTests;

public enum Do8State { Idle, Busy, Failed }

public sealed record Do8Go : ISignal;

public sealed class Do8Ctx
{
  public int Count { get; set; }
}

[TestTag("Builder")]
public class DoActivity_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DoActivity_Given_>();

  private static State StateOf(StateMachineDefinition stateMachineDefinition, Do8State do8State) =>
    stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(state => state.IdEnum.Equals(do8State));

  public static async Task Do_Twice_Should_Throw()
  {
    StateBuilder<Do8State, Do8Ctx> stateBuilder = Machine.Named<Do8State, Do8Ctx>("twice").State(Do8State.Idle)
      .Do(static (_, _) => Task.CompletedTask);

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => stateBuilder.Do<int>(static (_, _) => Task.FromResult(1), static (do8Ctx, result) => do8Ctx.Count = result)
    );

    invalidOperationException.Message.ShouldContain("doActivity 0..1");
    await Task.CompletedTask;
  }

  public static async Task OnFault_WithElse_Should_ThrowAtDone()
  {
    TransitionBuilder<Do8State, Do8Ctx, DoActivityFaulted> faultTransitionBuilder = Machine.Named<Do8State, Do8Ctx>("else").State(Do8State.Idle)
      .OnFault<TimeoutException>().Else().GoTo(Do8State.Failed);

    Should.Throw<InvalidOperationException>(() => faultTransitionBuilder.Done()).Message.ShouldContain("cannot use .Else()");
    await Task.CompletedTask;
  }

  public static async Task OnDoActivityFaulted_Should_ThrowAtDone()
  {
    TransitionBuilder<Do8State, Do8Ctx, DoActivityFaulted> signalTransitionBuilder = Machine.Named<Do8State, Do8Ctx>("record").State(Do8State.Idle)
      .On<DoActivityFaulted>().GoTo(Do8State.Failed);

    Should.Throw<InvalidOperationException>(() => signalTransitionBuilder.Done()).Message.ShouldContain("Use .OnFault<TException>()");
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerDoIntoStateDoActivity()
  {
    Func<Do8Ctx, CancellationToken, Task<int>> activity = static (_, _) => Task.FromResult(3);
    StateMachineBuilder<Do8State, Do8Ctx> stateMachineBuilder = Machine.Named<Do8State, Do8Ctx>("do")
      .Initial(Do8State.Idle)
      .State(Do8State.Idle).Do(activity, static (do8Ctx, result) => do8Ctx.Count = result).OnCompletion().GoTo(Do8State.Busy).Done().Done()
      .State(Do8State.Busy).Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    StateOf(stateMachineDefinition, Do8State.Idle).DoActivityDelegate.ShouldBeSameAs(activity);
    StateOf(stateMachineDefinition, Do8State.Busy).DoActivityDelegate.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerOnFaultIntoATransitionOnDoActivityFaulted()
  {
    StateMachineBuilder<Do8State, Do8Ctx> stateMachineBuilder = Machine.Named<Do8State, Do8Ctx>("fault")
      .Initial(Do8State.Idle)
      .State(Do8State.Idle)
        .Do(static (_, _) => Task.CompletedTask)
        .OnFault<TimeoutException>().GoTo(Do8State.Busy).Done()
        .OnFault().GoTo(Do8State.Failed).Done()
        .Done()
      .State(Do8State.Busy).Done()
      .State(Do8State.Failed).Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    Transition[] faults = stateMachineDefinition.Regions[0].Outgoing(StateOf(stateMachineDefinition, Do8State.Idle)).ToArray();
    faults.Length.ShouldBe(2);
    faults.ShouldAllBe(static faultTransition => faultTransition.Triggers.Single().SignalType == typeof(DoActivityFaulted));
    faults.Select(static faultTransition => faultTransition.FaultType).ShouldBe([typeof(TimeoutException), typeof(Exception)]);
    await Task.CompletedTask;
  }
}
