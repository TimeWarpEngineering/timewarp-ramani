#region Purpose
// Emits state invariants: the invariant checks, the pending violation and its
// resolution through the violation rows.
#endregion
#region Design
// Phase 4 pump, continued from machine-emitter.pump.cs:
// - Invariants: Enter_<s> returns at once while a violation is pending, and a state with invariants
//   checks them (FirstViolatedInvariantOf, declaration order) before State is set, recording the
//   violation as on entry. ResolveViolations handles the pending one, or the first one of an active
//   state, outermost first (ViolationAtOrAbove), through DispatchViolationOnEntry (the state's own
//   rows, Fire<s>OnInvariantViolatedOnEntry: no exit of the never-entered state) or DispatchViolation
//   (the state's rows, then its containers', as normal fire rows). Unhandled: a typed exception. A
//   chain longer than the state count throws instead of looping. With invariants, deep history records
//   only a simple or final leaf, since a leaf left by an entry violation can be a composite.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitInvariantPump
  (
    Writer writer,
    MachineModel machineModel,
    StateModel[] states,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? machineHierarchy
  )
  {
    const string Violated = "global::TimeWarp.Ramani.InvariantViolated";
    writer.Line("// Handles invariant violations until every active state's invariants hold: one found on entry (the state");
    writer.Line("// was not entered) or one of an active state, outermost first. Unhandled, it throws and restores configuration and history.");
    writer.Line("// isPendingOnly: only the violation found on entry, and any its handler finds on entry in turn.");
    writer.Line("private void ResolveViolations(bool isPendingOnly)");
    writer.Open();
    writer.Line("for (int handled = 0; ; handled++)");
    writer.Open();
    writer.Line($"{Violated}? violation = PendingViolation;");
    writer.Line($"{state} violated = ViolatedState;");
    writer.Line("bool isOnEntry = IsViolationOnEntry;");
    writer.Line("PendingViolation = null;");
    writer.Line("IsViolationOnEntry = false;");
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
    writer.Line($"if (handled > {states.Length})");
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

    EmitFirstViolatedInvariant(writer, machineModel, state);

    if (machineHierarchy is null)
    {
      writer.Line($"private {Violated}? FindActiveViolation(out {state} violated)");
      writer.Open();
      writer.Line("violated = State;");
      writer.Line($"return FirstViolatedInvariantOf(State) is string name ? new {Violated}(StateNameOf(State), name) : null;");
      writer.Close();
      writer.Blank();
    }
    else
    {
      writer.Line($"private {Violated}? FindActiveViolation(out {state} violated) => ViolationAtOrAbove(State, out violated);");
      writer.Blank();
      writer.Line("// Outermost first: a container's violation is handled before its substates'.");
      writer.Line($"private {Violated}? ViolationAtOrAbove({state} state, out {state} violated)");
      writer.Open();
      writer.Line($"if (ParentOf(state) is {state} parent && ViolationAtOrAbove(parent, out violated) is {Violated} outer)");
      writer.Open();
      writer.Line("return outer;");
      writer.Close();
      writer.Blank();
      writer.Line("violated = state;");
      writer.Line($"return FirstViolatedInvariantOf(state) is string name ? new {Violated}(StateNameOf(state), name) : null;");
      writer.Close();
      writer.Blank();
    }

    string[] handlers = transitions.Where(static transitionModel => transitionModel.IsViolation).Select(static transitionModel => transitionModel.Source).Distinct().ToArray();
    TriggerModel? violatedTriggerModel = transitions.FirstOrDefault(static transitionModel => transitionModel.IsViolation) is TransitionModel firstTransitionModel ? triggers[firstTransitionModel.TriggerId] : null;

    writer.Line("// An active state's violation: its own .OnViolation() transitions, then its containers' (14.2.3.9.4).");
    writer.Line($"private bool DispatchViolation({state} state, {Violated} signal)");
    writer.Open();
    if (handlers.Length == 0)
    {
      writer.Line("return false;");
    }
    else if (machineHierarchy is null)
    {
      writer.Line("switch (state)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"return {FireName(source, violatedTriggerModel!)}(signal);");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Close();
    }
    else
    {
      writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
      writer.Open();
      writer.Line("switch (source)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"if ({FireName(source, violatedTriggerModel!)}(signal))");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Blank();
        writer.Line("break;");
        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("return false;");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// A violation found on entry: only the violated state's own .OnViolation() transitions apply.");
    writer.Line($"private bool DispatchViolationOnEntry({state} state, {Violated} signal)");
    writer.Open();
    if (handlers.Length == 0)
    {
      writer.Line("return false;");
    }
    else
    {
      writer.Line("switch (state)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"return {FireName(source, violatedTriggerModel!)}OnEntry(signal);");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Close();
    }

    writer.Close();
    writer.Blank();
  }

  private static string InvariantMemberName(StateModel stateModel, int index) =>
    $"{stateModel.Name}Invariant{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

  private static void EmitFirstViolatedInvariant(Writer writer, MachineModel machineModel, string state)
  {
    StateModel[] withInvariants = machineModel.StatesEquatableArray.Where(static stateModel => stateModel.InvariantsEquatableArray.Length > 0).ToArray();
    writer.Line("// The first invariant of the state that does not hold, in declaration order; null when all hold.");
    writer.Line($"private string? FirstViolatedInvariantOf({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel stateModel in withInvariants)
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      InvariantModel[] invariants = stateModel.InvariantsEquatableArray.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        string literal = SymbolDisplay.FormatLiteral(invariants[i].Name, quote: true);
        writer.Line($"if (!{CallTarget(invariants[i].ConditionActivityModel, InvariantMemberName(stateModel, i))}(MachineContext))");
        writer.Open();
        writer.Line($"return {literal};");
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
  }
}
