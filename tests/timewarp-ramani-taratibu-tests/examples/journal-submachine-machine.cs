#region Purpose
// The 060-009 journal example: a containing machine (JournalSetMachine) whose Walking state holds a
// submachine (JournalChildMachine), journaled through MachineJournal, so the submachine's configuration
// goes through a journal row and back.
#endregion
#region Design
// A compact form of tests/timewarp-ramani-tests/examples/stacked-task-set-machine.cs: the child enters
// through claim or resume and leaves through done or blocked; the parent re-enters Walking per child.
// ChildAnswer carries the answer so a row's signal has a payload.
#endregion

namespace RamaniJournalExamples;

public enum JournalChild
{
  Implementing,
  Reviewing,
}

public enum JournalSet
{
  Walking,
  Summarizing,
}

public sealed record ChildAnswer(bool IsDone) : ISignal;

public sealed class JournalSetContext
{
  public int Child { get; set; }

  public bool Resume { get; init; }

  public List<string> Log { get; } = [];
}

public sealed partial class JournalChildMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalChild, JournalSetContext>("child")
      .EntryPoint("claim", to: JournalChild.Implementing)
      .EntryPoint("resume", to: JournalChild.Reviewing)
      .ExitPoint("done")
      .ExitPoint("blocked")
      .Initial(JournalChild.Implementing)
      .State(JournalChild.Implementing, stateBuilder => stateBuilder
        .Entry(static journalSetContext => journalSetContext.Log.Add($"implement {journalSetContext.Child}"))
        .On<ChildAnswer>().When(static (_, childAnswer) => childAnswer.IsDone).GoTo(JournalChild.Reviewing).Done()
        .On<ChildAnswer>().Else().ExitVia("blocked").Done())
      .State(JournalChild.Reviewing, stateBuilder => stateBuilder
        .Entry(static journalSetContext => journalSetContext.Log.Add($"review {journalSetContext.Child}"))
        .On<ChildAnswer>().When(static (_, childAnswer) => childAnswer.IsDone).ExitVia("done").Done()
        .On<ChildAnswer>().Else().ExitVia("blocked").Done())
      .Build();
}

public sealed partial class JournalSetMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalSet, JournalSetContext>("set")
      .Initial(JournalSet.Walking)
      .Submachine<JournalChildMachine>(JournalSet.Walking, stateBuilder => stateBuilder
        .Entry(static journalSetContext => journalSetContext.Child++)
        .ViaEntry("claim")
        .ViaEntry("resume", when: static journalSetContext => journalSetContext.Resume)
        .ViaExit("done", exitTransitionBuilder => exitTransitionBuilder.When(static journalSetContext => journalSetContext.Child < 2).GoTo(JournalSet.Walking))
        .ViaExit("done", exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(JournalSet.Summarizing))
        .ViaExit("blocked", exitTransitionBuilder => exitTransitionBuilder.GoTo(JournalSet.Summarizing)))
      .State(JournalSet.Summarizing, stateBuilder => stateBuilder
        .Entry(static journalSetContext => journalSetContext.Log.Add("summary"))
        .On<ChildAnswer>().Internal().Done())
      .Build();
}
