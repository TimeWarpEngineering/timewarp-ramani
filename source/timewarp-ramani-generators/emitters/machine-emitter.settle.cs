#region Purpose
// Emits how a phase-4 step settles: SettleStepStart, SettleStepEnd, the completion events
// (RunCompletions, DispatchCompletion) and IsActive, then the invariant, deferral and
// doActivity parts the machine uses.
#endregion
#region Design
// Phase 4 pump, continued from machine-emitter.pump.cs:
// - Completion: Enter_<s> queues s on CompletionPool after its entry behavior when s is simple with
//   completion rows, and queues the parent when s is a final substate of a composite with completion
//   rows. RunCompletions dispatches them first-in first-out to Fire<s>Completion, skipping a state no
//   longer active, bounded by MachineLimits.CompletionStepLimit.
// - Completion rows are Fire<s>Completion with guards `<s>CompletionGuard<i>`(context) and effects
//   `<s>CompletionEffect<i>`(context); violation rows are never inline and are not in the dispatch
//   switch, SignalsHandledIn or the HandledSignals arrays.
//
// EmitPump:
// The submachine of this state left through an exit point or completed.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitPump(Writer writer, MachineModel machineModel, string state, string nameText, MachineHierarchy? machineHierarchy)
  {
    StateModel[] states = machineModel.StatesEquatableArray.ToArray();
    TransitionModel[] transitions = machineModel.TransitionsEquatableArray.ToArray();
    TriggerModel[] triggers = machineModel.TriggersEquatableArray.ToArray();

    EmitSettle(writer, machineModel, state, nameText);
    if (machineModel.HasCompletions)
    {
      writer.Line($"private void DispatchCompletion({state} state)");
      writer.Open();
      writer.Line("switch (state)");
      writer.Open();
      HashSet<string> submachineStates = new(states.Where(static stateModel => stateModel.IsSubmachineState).Select(static stateModel => stateModel.Name), StringComparer.Ordinal);
      foreach (string source in transitions.Where(static transitionModel => transitionModel.IsCompletion).Select(static transitionModel => transitionModel.Source).Distinct().Where(source => !submachineStates.Contains(source)))
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"Fire{source}Completion();");
        writer.Line("return;");
        writer.Outdent();
      }

      foreach (StateModel submachineStateModel in states.Where(static stateModel => stateModel.IsSubmachineState))
      {
        writer.Line($"case {state}.{submachineStateModel.Name}:");
        writer.Indent();
        writer.Line($"Fire{submachineStateModel.Name}Submachine();");
        writer.Line("return;");
        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasCompletions || machineModel.HasDoActivities)
    {
      writer.Line($"private bool IsActive({state} state)");
      writer.Open();
      if (machineHierarchy is null)
      {
        writer.Line("return State == state;");
      }
      else
      {
        writer.Line($"for ({state}? level = State; level is {state} active; level = ParentOf(active))");
        writer.Open();
        writer.Line("if (active == state)");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Close();
        writer.Blank();
        writer.Line("return false;");
      }

      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasInvariants)
    {
      EmitInvariantPump(writer, machineModel, states, transitions, triggers, state, nameText, machineHierarchy);
    }

    if (machineModel.HasDeferrals)
    {
      EmitDeferralPump(writer, machineModel, states, state, nameText, machineHierarchy);
    }

    if (machineModel.HasDoActivities)
    {
      EmitActivityPump(writer, machineModel, states, transitions, state, nameText, machineHierarchy);
    }
  }

  private static void EmitSettle(Writer writer, MachineModel machineModel, string state, string nameText)
  {
    writer.Line("// Start of a step: every active state's invariants (facts drift between steps), then any completion");
    writer.Line("// events a violation transition queued.");
    writer.Line("private void SettleStepStart()");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
    }

    if (machineModel.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    writer.Close();
    writer.Blank();
    writer.Line("// End of a step: the violation found on entry, then completion events (dispatch priority, 14.2.3.8.3)");
    writer.Line("// with every active state's invariants after each, then those invariants once no completion is pending.");
    writer.Line("private void SettleStepEnd()");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: true);");
    }

    if (machineModel.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    if (machineModel.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
      if (machineModel.HasCompletions)
      {
        writer.Line("RunCompletions();");
      }
    }

    writer.Close();
    writer.Blank();

    if (machineModel.HasCompletions)
    {
      writer.Line("// Completion events fire only completion transitions; with none enabled the event is discarded.");
      writer.Line("private void RunCompletions()");
      writer.Open();
      writer.Line("int fired = 0;");
      writer.Line("while (CompletionPool.Count > 0)");
      writer.Open();
      writer.Line($"{state} completed = CompletionPool.Dequeue();");
      writer.Line("if (!IsActive(completed))");
      writer.Open();
      writer.Line("continue;");
      writer.Close();
      writer.Blank();
      writer.Line("if (++fired > global::TimeWarp.Ramani.MachineLimits.CompletionStepLimit)");
      writer.Open();
      writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': completion transitions keep firing without reaching a stable configuration (UML 2.5.1 14.2.3.9.1).\");");
      writer.Close();
      writer.Blank();
      if (machineModel.HasOrthogonalStates)
      {
        writer.Line("int row = SelectCompletion(completed);");
        writer.Line("if (row >= 0)");
        writer.Open();
        writer.Line("FireRow(row, null);");
        writer.Close();
      }
      else
      {
        writer.Line("DispatchCompletion(completed);");
      }

      if (machineModel.HasInvariants)
      {
        writer.Line("ResolveViolations(isPendingOnly: false);");
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }
}
