#region Purpose
// Emits the submachine side of 060-009: what a containing machine's generated code calls on a
// machine used as a submachine (SubmachineResult, EnterDefault, EnterVia_, DispatchAsSubmachine,
// ExitAsSubmachine, RestoreAsSubmachine).
#endregion
#region Design
// Submachines, emitted only for a machine with connection points or used as a submachine
// (HasSubmachineProtocol) and for a machine with a submachine state (HasSubmachineStates); any other
// machine keeps the code above. Decisions are in StateBuilder Design; the mechanics:
// - Submachine side (EmitSubmachineProtocol): a nested `SubmachineResult` enum (NotHandled, Refused,
//   Handled, Completed, ExitedVia_<point>; Refused carries SubmachineRefusal, task 008), IsSubmachine, EnterDefault and EnterVia_<point> (bind the context,
//   enter the path to the target, settle completion events), DispatchAsSubmachine (SettleStepStart,
//   Dispatch, SettleStepEnd unless an exit point was reached), ExitAsSubmachine (ExitConfiguration:
//   innermost first) and RestoreAsSubmachine (Restore(snapshot) under its own hash). A transition to an
//   exit point checks ThrowIfNotSubmachine before any exit, exits up to the top region, runs its effect,
//   and ReachExitPoint records the result and clears the completion pool (nothing is active). As a
//   submachine, Send throws and an unhandled signal does not call OnUnhandled (it falls through).
//
// EmitSubmachineProtocol:
// The submachine side: what a containing machine's generated code calls. A machine runs as a
// submachine between EnterVia_<point> (or EnterDefault, or RestoreAsSubmachine) and the step that
// leaves through an exit point, or ExitAsSubmachine. Each call is one part of the containing machine's
// run-to-completion step: it dispatches, then runs the completion events it generated (14.2.3.8.3),
// and answers what happened. The submachine has no event pool of its own while it runs as one.
// A refusal is reported to the containing machine with its reason, not as NotHandled.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitSubmachineProtocol(Writer writer, MachineModel machineModel, string state, string context, string nameText, MachineHierarchy? machineHierarchy)
  {
    ConnectionPointModel[] entries = machineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => connectionPointModel.IsEntry).ToArray();
    ConnectionPointModel[] exits = machineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => !connectionPointModel.IsEntry).ToArray();
    bool isPump = machineModel.HasRunToCompletionPump;

    writer.Line("/// <summary>What a step of this machine did as the submachine of a containing submachine state (UML 2.5.1 14.2.3.4.7, 060-009).</summary>");
    writer.Line("public enum SubmachineResult");
    writer.Open();
    writer.Line("/// <summary>No transition of the submachine was enabled; the containing state's own transitions are tried next.</summary>");
    writer.Line("NotHandled,");
    writer.Blank();
    writer.Line("/// <summary>A Refuse or RefuseOthers row of the submachine refused the signal (reason in SubmachineRefusal); the containing machine reports Refused and its own transitions do not fire.</summary>");
    writer.Line("Refused,");
    writer.Blank();
    writer.Line("/// <summary>The submachine took the signal, or was entered, and is still active.</summary>");
    writer.Line("Handled,");
    writer.Blank();
    writer.Line("/// <summary>The submachine entered a final state of its top region, so the submachine state completes (UML 2.5.1 14.2.3.8.3).</summary>");
    writer.Line("Completed,");
    foreach (ConnectionPointModel exitConnectionPointModel in exits)
    {
      writer.Blank();
      writer.Line($"/// <summary>The submachine left through exit point '{exitConnectionPointModel.Name}' (UML 2.5.1 14.2.3.7 exitPoint).</summary>");
      writer.Line($"ExitedVia_{exitConnectionPointModel.Name},");
    }

    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>Gets a value indicating whether this machine runs as the submachine of a containing machine's submachine state.</summary>");
    writer.Line("public bool IsSubmachine { get; private set; }");
    writer.Blank();
    writer.Line("/// <summary>Gets the reason of the last step DispatchAsSubmachine answered Refused, else null.</summary>");
    writer.Line("public string? SubmachineRefusal { get; private set; }");
    writer.Blank();

    void EmitEnter(string method, string summary, Action body)
    {
      writer.Line("/// <summary>");
      writer.Line($"/// {summary} Binds the context of the containing machine and runs the completion events");
      writer.Line("/// the entry generated. Called by the containing machine's generated code (060-009).");
      writer.Line("/// </summary>");
      writer.Line("/// <param name=\"context\">The containing machine's context object.</param>");
      writer.Line("/// <returns>Handled, or Completed or ExitedVia_ when the entry already led there.</returns>");
      writer.Line($"public SubmachineResult {method}({context} context)");
      writer.Open();
      writer.Line("BeginSubmachine(context);");
      writer.Line("try");
      writer.Open();
      body();
      writer.Line("return EndSubmachineStep(isTaken: true, wasCompleted: false);");
      writer.Close();
      EmitSubmachineCatchFinally(writer, isPump);
      writer.Close();
      writer.Blank();
    }

    EmitEnter("EnterDefault", "Enters this machine as a submachine by default entry: its initial transition (UML 2.5.1 14.2.3.4.7).", () =>
    {
      if (machineHierarchy is null)
      {
        writer.Line($"Enter_{machineModel.InitialState}();");
      }
      else
      {
        EmitEnterPath(writer, machineHierarchy, null, machineModel.InitialState!);
      }
    });
    foreach (ConnectionPointModel connectionPointModel in entries)
    {
      EmitEnter($"EnterVia_{connectionPointModel.Name}", $"Enters this machine as a submachine through entry point '{connectionPointModel.Name}', into '{connectionPointModel.Target}' (UML 2.5.1 14.2.3.7 entryPoint).", () =>
      {
        if (machineHierarchy is null)
        {
          writer.Line($"Enter_{connectionPointModel.Target}();");
        }
        else
        {
          EmitEnterPath(writer, machineHierarchy, null, connectionPointModel.Target!);
        }
      });
    }

    writer.Line("/// <summary>");
    writer.Line("/// Dispatches a signal the containing machine received while its submachine state is active: the");
    writer.Line("/// submachine sees it first (UML 2.5.1 14.2.3.4.7). Called by the containing machine's generated code.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line("/// <returns>NotHandled when no transition was enabled, else Handled, Completed or ExitedVia_.</returns>");
    writer.Line($"public SubmachineResult DispatchAsSubmachine({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not active as a submachine.\");");
    writer.Close();
    writer.Blank();
    writer.Line("bool wasCompleted = IsCompleted;");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("SubmachineRefusal = null;");
    if (isPump)
    {
      writer.Line("SettleStepStart();");
    }

    if (machineModel.HasRefuseStep)
    {
      writer.Line($"{OutcomeType} outcome = Dispatch(signal);");
      writer.Line($"SubmachineResult result = EndSubmachineStep(outcome == {OutcomeType}.Taken, wasCompleted);");
      writer.Line($"if (outcome == {OutcomeType}.Refused)");
      writer.Open();
      writer.Line("SubmachineRefusal = StepRefusal;");
      writer.Line("return SubmachineResult.Refused;");
      writer.Close();
      writer.Blank();
      writer.Line("return result;");
    }
    else
    {
      writer.Line(machineModel.DispatchReturnsOutcome ? $"bool isTaken = Dispatch(signal) == {OutcomeType}.Taken;" : "bool isTaken = Dispatch(signal);");
      writer.Line("return EndSubmachineStep(isTaken, wasCompleted);");
    }
    writer.Close();
    EmitSubmachineCatchFinally(writer, isPump);
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Exits every active state of this submachine, innermost first, because the containing submachine");
    writer.Line("/// state is exited (UML 2.5.1 14.2.3.4.6). Does nothing when the submachine is not active.");
    writer.Line("/// </summary>");
    writer.Line("public void ExitAsSubmachine()");
    writer.Open();
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("ExitConfiguration();");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
    writer.Blank();
    writer.Line("EndSubmachine();");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Restores this machine as the active submachine of a containing machine being restored (060-009):");
    writer.Line("/// the configuration is checked and set as by Restore(snapshot, context), and no behavior runs.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"configuration\">The submachine's stored configuration.</param>");
    writer.Line("/// <param name=\"context\">The containing machine's context object.</param>");
    writer.Line($"public void RestoreAsSubmachine({ConfigurationType} configuration, {context} context)");
    writer.Open();
    writer.Line("Restore(new global::TimeWarp.Ramani.MachineSnapshot(DefinitionHash, configuration), context);");
    writer.Line("IsSubmachine = true;");
    writer.Line("SubmachineExit = null;");
    writer.Close();
    writer.Blank();

    writer.Line($"private void BeginSubmachine({context} context)");
    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("MachineContext = context;");
    writer.Line("IsStarted = true;");
    writer.Line("IsSubmachine = true;");
    writer.Line("SubmachineExit = null;");
    writer.Line("IsInStep = true;");
    writer.Close();
    writer.Blank();

    writer.Line("// The end of a submachine step: the completion events it generated, then what the containing state");
    writer.Line("// needs to know. After an exit point nothing is active, so no completion event runs.");
    writer.Line("private SubmachineResult EndSubmachineStep(bool isTaken, bool wasCompleted)");
    writer.Open();
    if (isPump)
    {
      writer.Line("if (SubmachineExit is null)");
      writer.Open();
      writer.Line("SettleStepEnd();");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (SubmachineExit is SubmachineResult exit)");
    writer.Open();
    writer.Line("EndSubmachine();");
    writer.Line("return exit;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsCompleted && !wasCompleted)");
    writer.Open();
    writer.Line("return SubmachineResult.Completed;");
    writer.Close();
    writer.Blank();
    writer.Line("return isTaken ? SubmachineResult.Handled : SubmachineResult.NotHandled;");
    writer.Close();
    writer.Blank();

    writer.Line("private void EndSubmachine()");
    writer.Open();
    writer.Line("IsStarted = false;");
    writer.Line("IsSubmachine = false;");
    writer.Line("SubmachineExit = null;");
    if (machineModel.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// An exit point is a way out of a submachine; a machine started on its own refuses it before any exit.");
    writer.Line("private void ThrowIfNotSubmachine(string exitPoint)");
    writer.Open();
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' reached exit point '\" + exitPoint + \"', but it does not run as a submachine: an exit point leaves a submachine state (UML 2.5.1 14.2.3.7 exitPoint).\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// Every state was exited and the effect ran: the containing submachine state continues (14.2.3.5).");
    writer.Line("private void ReachExitPoint(SubmachineResult exit)");
    writer.Open();
    writer.Line("SubmachineExit = exit;");
    if (machineModel.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    writer.Close();
    writer.Blank();

    StateModel[] all = machineModel.StatesEquatableArray.ToArray();
    bool hasHistory = all.Any(static stateModel => stateModel.HistoryModel is not null);
    writer.Line("// Exits every active state, innermost first (UML 2.5.1 14.2.3.4.6). A final state of the top region has no exit.");
    writer.Line("private void ExitConfiguration()");
    writer.Open();
    if (hasHistory)
    {
      writer.Line($"{state} leaf = State;");
    }

    writer.Line("while (true)");
    writer.Open();
    writer.Line("switch (State)");
    writer.Open();
    foreach (StateModel stateModel in all.Where(static stateModel => !(stateModel.IsFinal && stateModel.Parent is null)))
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      writer.Line($"Exit_{stateModel.Name}({(stateModel.HistoryModel is null ? string.Empty : "leaf")});");
      writer.Line(stateModel.Parent is null ? "return;" : "break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitSubmachineCatchFinally(Writer writer, bool isPump)
  {
    writer.Line("catch");
    writer.Open();
    writer.Line(isPump ? "AbortStep();" : "EventPool.Clear();");
    writer.Line("throw;");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
  }
}
