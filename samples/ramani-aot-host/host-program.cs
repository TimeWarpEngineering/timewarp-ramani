#region Purpose
// Publishes as NativeAOT and runs the 060-002 example traces against the generated TaskPhaseMachine,
// printing every state it reaches. Exit code 0 means every trace ended where example.md (d) says.
#endregion
#region Design
// The machine source is the test project's examples/task-phase-machine.cs, linked by the csproj, so
// the sample runs exactly the machine the 060-002 traces and conformance tests pin. The generator
// is an analyzer reference only; the binary holds the emitted switch dispatch and nothing else.
//
// The checks here repeat tests/timewarp-ramani-tests/machine/task-phase.traces.cs without a test
// framework (Jaribu and Shouldly are not trimmed or AOT-published). Each trace lists its steps
// (signal, expected state) and the expected entry-action log, discard records and completion.
// After the traces the machine is drawn as SVG, so the adapter and the Pele renderer are
// trimmed and AOT-compiled here as well.
// Task 008: then the exhaustive DoorMachine (door-machine.cs) runs one trace that prints each step's
// outcome: Taken, Refused with the reason from MachineStep.Reason and the SignalRefused event, and
// Ignored for a signal outside the declared universe (SignalIgnored).
// A mismatch prints FAIL with the trace and the step, and Main returns 1.
//
// No new UML semantics. The rules the traces touch are 14.2.3.9.1 (run-to-completion
// and discard of an event no transition handles) and 14.2.3.6 (a final state completes the region).
//
// The project sets TreatWarningsAsErrors, so a trim (IL2xxx) or AOT (IL3xxx) warning fails publish.
// Nothing here suppresses one. The OnUnhandled hook in the machine reads Type.Name, which NativeAOT
// keeps for the signal records the dispatch references.
//
// DrawDiagram:
// The machine drawn as a state diagram through TimeWarp.Ramani.Pele and the C# Pele port, so the
// trimmed NativeAOT publish (warnings as errors) covers the adapter and the renderer too.
//
// RunDoor:
// Taken, Refused (with its reason) and Ignored, each told apart by the step outcome.
//
// Out:
// Smoke host has no composition root, so no ITerminal to inject. Stdout and stderr are the CI signal.
//
// Doorbell:
// A signal outside the door's declared universe: UML discards it, so it is Ignored.
#endregion

namespace RamaniAotHost;

public static class HostProgram
{
  public static int Main()
  {
    Trace[] traces =
    [
      new(
        "1 Backlog -> ToDo -> Claimed -> InProgress -> Archived",
        RestoreTaskPhase: null,
        [
          new(new MoveToDo(), TaskPhase.ToDo),
          new(new Claim(), TaskPhase.Claimed),
          new(new MoveInProgress(), TaskPhase.InProgress),
          new(new Archive(), TaskPhase.Archived),
        ],
        Log: ["write in-progress column"],
        Discarded: [],
        Completed: true),
      new(
        "2 Claim then release to Backlog",
        RestoreTaskPhase: null,
        [
          new(new Claim(), TaskPhase.Claimed),
          new(new MoveToDo(), TaskPhase.ToDo),
          new(new MoveBacklog(), TaskPhase.Backlog),
        ],
        Log: [],
        Discarded: [],
        Completed: false),
      new(
        "3 MoveInProgress discarded from Backlog and ToDo",
        RestoreTaskPhase: null,
        [
          new(new MoveInProgress(), TaskPhase.Backlog),
          new(new MoveToDo(), TaskPhase.ToDo),
          new(new MoveInProgress(), TaskPhase.ToDo),
        ],
        Log: [],
        Discarded:
        [
          "Backlog + MoveInProgress (legal: MoveToDo, Claim, Archive)",
          "ToDo + MoveInProgress (legal: MoveBacklog, Claim, Archive)",
        ],
        Completed: false),
      new(
        "4 Second Claim discarded",
        RestoreTaskPhase: null,
        [
          new(new Claim(), TaskPhase.Claimed),
          new(new Claim(), TaskPhase.Claimed),
        ],
        Log: [],
        Discarded: ["Claimed + Claim (legal: MoveBacklog, MoveToDo, MoveInProgress, Archive)"],
        Completed: false),
      new(
        "5 Done -> Collected, MoveInProgress discarded, Archived",
        RestoreTaskPhase: TaskPhase.Done,
        [
          new(new Collect(), TaskPhase.Collected),
          new(new MoveInProgress(), TaskPhase.Collected),
          new(new Archive(), TaskPhase.Archived),
        ],
        Log: ["release claim and remove worktree"],
        Discarded: ["Collected + MoveInProgress (legal: Archive)"],
        Completed: true),
      new(
        "6 Archived discards every signal",
        RestoreTaskPhase: TaskPhase.Archived,
        [
          new(new MoveToDo(), TaskPhase.Archived),
        ],
        Log: [],
        Discarded: ["Archived + MoveToDo (legal: )"],
        Completed: true),
      new(
        "7 Restored PrOpen -> InProgress",
        RestoreTaskPhase: TaskPhase.PrOpen,
        [
          new(new MoveInProgress(), TaskPhase.InProgress),
        ],
        Log: ["write in-progress column"],
        Discarded: [],
        Completed: false),
    ];

    Out($"Ramani NativeAOT host: machine '{TaskPhaseMachine.MachineName}', {traces.Length} traces");
    int failures = 0;
    foreach (Trace trace in traces)
    {
      if (!Run(trace))
      {
        failures++;
      }
    }

    if (failures > 0)
    {
      Err($"FAIL: {failures} of {traces.Length} traces failed.");
      return 1;
    }

    Out($"PASS: {traces.Length} traces.");
    return DrawDiagram() && RunDoor() ? 0 : 1;
  }

  private static bool DrawDiagram()
  {
    string svg = TimeWarp.Ramani.Pele.RamaniStateDiagram.Render(TaskPhaseMachine.Definition()).Svg;
    if (!svg.StartsWith("<svg", StringComparison.Ordinal) || !svg.Contains(">Backlog<", StringComparison.Ordinal))
    {
      Err("FAIL: the state diagram SVG does not show the machine.");
      return false;
    }

    Out($"PASS: state diagram, {svg.Length} characters of SVG.");
    return true;
  }

  private static bool RunDoor()
  {
    DoorMachine doorMachine = new();
    DoorLog doorLog = new();
    StepRecorder stepRecorder = new();
    doorMachine.MachineStepObserver = stepRecorder;
    doorMachine.SignalRefused += refusedSignal => doorLog.Entries.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    doorMachine.SignalIgnored += ignoredSignal => doorLog.Entries.Add($"ignored {ignoredSignal.Signal.GetType().Name} in {string.Join(", ", ignoredSignal.MachineConfiguration.ActiveStates)}");
    doorMachine.Start(doorLog);
    ISignal[] signals = [new CloseDoor(), new OpenDoor(), new LockDoor(), new CloseDoor(), new Doorbell()];
    foreach (ISignal signal in signals)
    {
      doorMachine.Send(signal);
    }

    string[] outcomes = stepRecorder.Steps.Skip(1).Select(static machineStep => machineStep.Reason is string reason ? $"{machineStep.MachineStepOutcome} ({reason})" : machineStep.MachineStepOutcome.ToString()).ToArray();
    string[] expected =
    [
      "Refused (the door is already closed)",
      "Taken",
      "Refused (the door is open; LockDoor needs it closed)",
      "Taken",
      "Ignored",
    ];
    Out("Door (exhaustive, task 008)");
    foreach (string line in outcomes.Zip(signals, static (outcome, signal) => $"  {signal.GetType().Name,-10} -> {outcome}"))
    {
      Out(line);
    }

    if (!outcomes.SequenceEqual(expected, StringComparer.Ordinal) || doorLog.Entries.Count != 3 || doorMachine.State != DoorState.Closed)
    {
      Err($"FAIL: door outcomes [{string.Join("; ", outcomes)}], events [{string.Join("; ", doorLog.Entries)}], state {doorMachine.State}.");
      return false;
    }

    Out("PASS: door outcomes and events.");
    return true;
  }

  private static bool Run(Trace trace)
  {
    TaskPhaseMachine taskPhaseMachine = new();
    TaskContext taskContext = new();
    if (trace.RestoreTaskPhase is TaskPhase restoredTaskPhase)
    {
      taskPhaseMachine.Restore(restoredTaskPhase, taskContext);
    }
    else
    {
      taskPhaseMachine.Start(taskContext);
    }

    Out($"Trace {trace.Name}");
    Out($"  start {taskPhaseMachine.State}");
    TaskPhase expectedStartTaskPhase = trace.RestoreTaskPhase ?? TaskPhase.Backlog;
    if (taskPhaseMachine.State != expectedStartTaskPhase)
    {
      return Fail(trace, $"started in {taskPhaseMachine.State}, expected {expectedStartTaskPhase}");
    }

    foreach (TraceStep traceStep in trace.Steps)
    {
      taskPhaseMachine.Send(traceStep.Signal);
      Out($"  {traceStep.Signal.GetType().Name,-15} -> {taskPhaseMachine.State}");
      if (taskPhaseMachine.State != traceStep.ExpectedTaskPhase)
      {
        return Fail(trace, $"after {traceStep.Signal.GetType().Name} the state is {taskPhaseMachine.State}, expected {traceStep.ExpectedTaskPhase}");
      }
    }

    if (!taskContext.Log.SequenceEqual(trace.Log, StringComparer.Ordinal))
    {
      return Fail(trace, $"entry log [{string.Join("; ", taskContext.Log)}], expected [{string.Join("; ", trace.Log)}]");
    }

    if (!taskPhaseMachine.Discarded.SequenceEqual(trace.Discarded, StringComparer.Ordinal))
    {
      return Fail(trace, $"discarded [{string.Join("; ", taskPhaseMachine.Discarded)}], expected [{string.Join("; ", trace.Discarded)}]");
    }

    if (taskPhaseMachine.IsCompleted != trace.Completed)
    {
      return Fail(trace, $"IsCompleted is {taskPhaseMachine.IsCompleted}, expected {trace.Completed}");
    }

    foreach (string discard in taskPhaseMachine.Discarded)
    {
      Out($"  discarded {discard}");
    }

    Out($"  ok{(taskPhaseMachine.IsCompleted ? " (completed)" : string.Empty)}");
    return true;
  }

  private static bool Fail(Trace trace, string message)
  {
    Err($"  FAIL trace {trace.Name}: {message}");
    return false;
  }

#pragma warning disable RS0030
  private static void Out(string line) => Console.WriteLine(line);

  private static void Err(string line) => Console.Error.WriteLine(line);
#pragma warning restore RS0030

  private sealed record TraceStep(ISignal Signal, TaskPhase ExpectedTaskPhase);

  private sealed record Doorbell : ISignal;

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private sealed record Trace(
    string Name,
    TaskPhase? RestoreTaskPhase,
    TraceStep[] Steps,
    string[] Log,
    string[] Discarded,
    bool Completed);
}
