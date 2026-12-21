#region Purpose
// Emits the invariant checks of a machine with an orthogonal state, over the whole
// configuration, and the queued refused entries.
#endregion
#region Design
// Invariants (060-007 policy, over the whole configuration). The checks at the start and at the end of a
// step visit every active state of every region, outermost first, regions in declaration order. A state
// whose invariant fails on entry is not entered, and nothing below it in that compound transition is
// (IsEntryBlocked); unlike the single-region pump, states of the other regions keep being entered, so
// the configuration stays one state per region. Refused entries queue in order (PendingEntryViolations)
// and are handled by the refused state's own `.OnViolation()` rows; one whose container left the
// configuration meanwhile (an earlier handler exited it) is dropped as moot.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalInvariants(Writer writer, MachineModel machineModel, string state, string nameText)
  {
    const string Violated = "global::TimeWarp.Ramani.InvariantViolated";
    writer.Line("// Handles invariant violations until every active state's invariants hold: a refused entry (the state was");
    writer.Line("// not entered), or the first active state of the configuration whose invariant fails. Unhandled, it throws.");
    writer.Line("private void ResolveViolations(bool isPendingOnly)");
    writer.Open();
    writer.Line("for (int handled = 0; ; handled++)");
    writer.Open();
    writer.Line($"{Violated}? violation = null;");
    writer.Line($"{state} violated = default;");
    writer.Line("bool isOnEntry = false;");
    writer.Line("while (violation is null && PendingEntryViolations.Count > 0)");
    writer.Open();
    writer.Line($"({Violated} pending, {state} refused) = PendingEntryViolations[0];");
    writer.Line("PendingEntryViolations.RemoveAt(0);");
    writer.Line("if (IsEntryStillPending(refused))");
    writer.Open();
    writer.Line("violation = pending;");
    writer.Line("violated = refused;");
    writer.Line("isOnEntry = true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("if (isPendingOnly)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("violation = FindActiveViolation(out violated);");
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"if (handled > {machineModel.StatesEquatableArray.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)})");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': violation transitions keep entering states whose invariants do not hold; the configuration does not settle.\");");
    writer.Close();
    writer.Blank();
    writer.Line("StepViolations.Add(violation);");
    writer.Line("if (!(isOnEntry ? DispatchViolationOnEntry(violated, violation) : DispatchViolation(violated, violation)))");
    writer.Open();
    writer.Line("throw new global::TimeWarp.Ramani.MachineInvariantViolatedException(MachineName, violation.State, violation.Invariant, isOnEntry);");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// A refused entry still matters while its container is active and its region has no active state.");
    writer.Line($"private bool IsEntryStillPending({state} refused) => ActiveIn[RegionOf(refused)] is null && (ParentOf(refused) is not {state} parent || IsActive(parent));");
    writer.Blank();
    writer.Line("// A state below a refused one is not entered either: the rest of that compound transition is not entered.");
    writer.Line($"private bool IsEntryBlocked({state} state)");
    writer.Open();
    writer.Line($"foreach (({Violated} _, {state} refused) in PendingEntryViolations)");
    writer.Open();
    writer.Line("if (state == refused || IsInside(state, refused))");
    writer.Open();
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();

    writer.Line("// The first invariant of the state that does not hold, in declaration order; null when all hold.");
    writer.Line($"private string? FirstViolatedInvariantOf({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.InvariantsEquatableArray.Length > 0))
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      InvariantModel[] invariants = stateModel.InvariantsEquatableArray.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        writer.Line($"if (!{CallTarget(invariants[i].ConditionActivityModel, InvariantMemberName(stateModel, i))}(MachineContext))");
        writer.Open();
        writer.Line($"return {SymbolDisplay.FormatLiteral(invariants[i].Name, quote: true)};");
        writer.Close();
        writer.Blank();
      }

      writer.Line("return null;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return null;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// Every active state of every region, outermost first: a container's violation is handled before its substates'.");
    writer.Line($"private {Violated}? FindActiveViolation(out {state} violated)");
    writer.Open();
    writer.Line($"foreach ({state} active in ActiveStateList())");
    writer.Open();
    writer.Line("if (FirstViolatedInvariantOf(active) is string name)");
    writer.Open();
    writer.Line("violated = active;");
    writer.Line($"return new {Violated}(StateNameOf(active), name);");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("violated = default;");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();

    writer.Line("// An active state's violation: its own .OnViolation() transitions, then its containers' (14.2.3.9.4).");
    writer.Line($"private bool DispatchViolation({state} state, {Violated} signal)");
    writer.Open();
    writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
    writer.Open();
    writer.Line("int row = SelectViolation(source, signal);");
    writer.Line("if (row >= 0)");
    writer.Open();
    writer.Line("FireRow(row, signal);");
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
    writer.Line("// A refused entry: only the refused state's own .OnViolation() transitions apply, and it is not exited.");
    writer.Line($"private bool DispatchViolationOnEntry({state} state, {Violated} signal)");
    writer.Open();
    writer.Line("int row = SelectViolation(state, signal);");
    writer.Line("if (row < 0)");
    writer.Open();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
    writer.Line("FireRowOnEntry(row, signal);");
    writer.Line("return true;");
    writer.Close();
    writer.Blank();
  }
}
