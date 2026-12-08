#region Purpose
// Emits the containing side of 060-009: a field per submachine state, entering, dispatching to
// and exiting the submachine, and restoring its slot from a snapshot.
#endregion
#region Design
// Submachines, continued from machine-emitter.submachine-protocol.cs:
// - Containing side (EmitSubmachineStates): a `<S>Submachine` field per submachine state. Enter_<S>
//   runs the entry behavior, then EnterSubmachine_<S> (entry reference guards, fail fast on two, else the
//   unguarded reference, else EnterDefault); Exit_<S> calls ExitAsSubmachine before the exit behavior.
//   Dispatch asks DispatchSubmachine(level) at each level before that level's rows. A Completed or
//   ExitedVia_ result is stored and the state is queued on the completion pool, so a machine with a
//   submachine state always has the run-to-completion pump (HasCompletions); DispatchCompletion calls
//   Fire<S>Submachine, which fires Fire<S>ExitVia_<point> (the ViaExit group, a completion-style Fire
//   method with `<S>ExitVia_<point>Guard/Effect` members) or Fire<S>Completion, and throws for an exit
//   point with no enabled or no binding. The bound transition therefore fires in the same step, after
//   the step's own transition and before the step is reported. Configuration adds SubmachineSlots();
//   Restore(snapshot) checks the slots with the rest and calls RestoreAsSubmachine before anything of
//   this machine changes.
//
// EmitRestoreSubmachines:
// Restore(snapshot): one submachine slot per active submachine state, checked with the rest before
// anything changes; the submachine's own Restore checks its configuration (and refuses it) before this
// machine changes.
//
// EmitSubmachineStates:
// The containing side: a field per submachine state holds its submachine. Entering the state enters
// the submachine; a signal reaches it first; an exit or completion it reports is queued on the
// completion pool, so the bound transition fires in this step, after the step's own transition.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private const string SubmachineSlotType = "global::TimeWarp.Ramani.MachineSubmachineSlot";

  private const string NotValidType = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";

  private static void EmitSubmachineFields(Writer writer, MachineModel model)
  {
    if (model.HasSubmachineProtocol)
    {
      writer.Line("private SubmachineResult? SubmachineExit;");
    }

    foreach (StateModel s in model.States.Where(static s => s.IsSubmachineState))
    {
      string type = s.Submachine!.TypeName;
      writer.Line($"private readonly {type} {s.Name}Submachine = new();");
      writer.Line($"private {type}.SubmachineResult {s.Name}SubmachineResult;");
    }
  }

  private static void EmitSubmachineSendCheck(Writer writer, MachineModel model, string nameText)
  {
    if (!model.HasSubmachineProtocol)
    {
      return;
    }

    writer.Line("if (IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' runs as a submachine; send the signal to its containing machine, which dispatches it here first (UML 2.5.1 14.2.3.4.7).\");");
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestoreSubmachines(Writer writer, MachineModel model, string configuration, string leaf, string context)
  {
    StateModel[] submachineStates = model.States.Where(static s => s.IsSubmachineState).ToArray();
    if (submachineStates.Length == 0)
    {
      return;
    }

    string state = model.StateTypeName;
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"{SubmachineSlotType}? {Camel(s.Name)}SubmachineSlot = null;");
    }

    writer.Line($"foreach ({SubmachineSlotType} slot in {configuration}.Submachines ?? global::System.Array.Empty<{SubmachineSlotType}>())");
    writer.Open();
    writer.Line("switch (slot.State)");
    writer.Open();
    foreach (StateModel s in submachineStates)
    {
      string local = $"{Camel(s.Name)}SubmachineSlot";
      writer.Line($"case \"{s.Name}\" when {leaf} == {state}.{s.Name} && {local} is null:");
      writer.Indent();
      writer.Line($"{local} = slot;");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new {NotValidType}(MachineName, {configuration}, \"'\" + slot.State + \"' is not an active submachine state, or has two submachine slots\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
    foreach (StateModel s in submachineStates)
    {
      string local = $"{Camel(s.Name)}SubmachineSlot";
      writer.Line($"if ({leaf} == {state}.{s.Name} && {local} is null)");
      writer.Open();
      writer.Line($"throw new {NotValidType}(MachineName, {configuration}, \"submachine state '{s.Name}' is active, but the configuration holds no configuration of its submachine\");");
      writer.Close();
      writer.Blank();
      writer.Line($"if ({local} is not null)");
      writer.Open();
      writer.Line($"{s.Name}Submachine.RestoreAsSubmachine({local}.Configuration, {context});");
      writer.Close();
      writer.Blank();
    }
  }

  private static void EmitSubmachineStates(Writer writer, MachineModel model, string state, string nameText)
  {
    StateModel[] submachineStates = model.States.Where(static s => s.IsSubmachineState).ToArray();
    if (submachineStates.Length == 0)
    {
      return;
    }

    writer.Line("// 060-009: the signal reaches an active submachine first (UML 2.5.1 14.2.3.4.7); true when it took it.");
    writer.Line("// Task 008 review M3: a submachine that refused the signal consumed it too; refusal holds its reason.");
    writer.Line($"private bool DispatchSubmachine({state} state, {SignalType} signal, out string? refusal)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"return Take{s.Name}Submachine({s.Name}Submachine.DispatchAsSubmachine(signal), out refusal);");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("refusal = null;");
    writer.Line("return false;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    foreach (StateModel s in submachineStates)
    {
      string resultType = $"{s.Submachine!.TypeName}.SubmachineResult";
      writer.Line($"private bool Take{s.Name}Submachine({resultType} result, out string? refusal)");
      writer.Open();
      writer.Line($"if (result == {resultType}.Refused)");
      writer.Open();
      writer.Line($"refusal = {s.Name}Submachine.SubmachineRefusal ?? string.Empty;");
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
      writer.Line("refusal = null;");
      writer.Line($"return Settle{s.Name}Submachine(result);");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"private {SubmachineSlotType}[]? SubmachineSlots()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{SubmachineSlotType}>? slots = null;");
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"if ({s.Name}Submachine.IsSubmachine && IsActive({state}.{s.Name}))");
      writer.Open();
      writer.Line($"(slots ??= new()).Add(new {SubmachineSlotType}(\"{s.Name}\", {s.Name}Submachine.Configuration));");
      writer.Close();
      writer.Blank();
    }

    writer.Line("return slots?.ToArray();");
    writer.Close();
    writer.Blank();

    foreach (StateModel s in submachineStates)
    {
      SubmachineModel submachine = s.Submachine!;
      string resultType = $"{submachine.TypeName}.SubmachineResult";
      EntryReferenceModel[] references = submachine.Entries.ToArray();
      writer.Line($"// Enters the submachine of {s.Name}: through the entry point whose reference guard holds, else the");
      writer.Line("// unguarded reference, else by default entry (UML 2.5.1 14.2.3.4.7, 14.2.3.5).");
      writer.Line($"private void EnterSubmachine_{s.Name}()");
      writer.Open();
      List<int> guarded = [];
      int unguarded = -1;
      for (int i = 0; i < references.Length; i++)
      {
        if (references[i].Guard is ActivityModel guard)
        {
          guarded.Add(i);
          writer.Line($"bool enabled{i} = {CallTarget(guard, EntryGuardName(s, i))}(MachineContext);");
        }
        else
        {
          unguarded = i;
        }
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': in submachine state '{s.Name}', more than one entry reference guard holds. Guards of entry references must be mutually exclusive; Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4).\");");
        writer.Close();
        writer.Blank();
      }

      string fallback = unguarded >= 0
        ? $"{s.Name}Submachine.EnterVia_{references[unguarded].Name}(MachineContext)"
        : $"{s.Name}Submachine.EnterDefault(MachineContext)";
      string choice = fallback;
      for (int g = guarded.Count - 1; g >= 0; g--)
      {
        int i = guarded[g];
        choice = $"enabled{i} ? {s.Name}Submachine.EnterVia_{references[i].Name}(MachineContext) : {choice}";
      }

      writer.Line($"{resultType} result = {choice};");
      writer.Line($"Settle{s.Name}Submachine(result);");
      writer.Close();
      writer.Blank();

      writer.Line($"private bool Settle{s.Name}Submachine({resultType} result)");
      writer.Open();
      writer.Line("switch (result)");
      writer.Open();
      writer.Line($"case {resultType}.NotHandled:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Line($"case {resultType}.Handled:");
      writer.Indent();
      writer.Line("return true;");
      writer.Outdent();
      writer.Line("default:");
      writer.Indent();
      writer.Line($"{s.Name}SubmachineResult = result;");
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
      writer.Line("return true;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();

      bool hasCompletion = model.Transitions.Any(transition => transition.IsCompletion && transition.Source == s.Name);
      HashSet<string> bound = new(model.Transitions.Where(transition => transition.Source == s.Name && transition.IsViaExit).Select(static transition => transition.ViaExitPoint!), StringComparer.Ordinal);
      writer.Line($"// The submachine of {s.Name} left through an exit point: the transition bound to it (14.2.3.5). Or it");
      writer.Line("// completed: the submachine state's completion transitions (14.2.3.4.7, 14.2.3.8.3).");
      writer.Line($"private void Fire{s.Name}Submachine()");
      writer.Open();
      writer.Line($"{resultType} result = {s.Name}SubmachineResult;");
      writer.Line($"{s.Name}SubmachineResult = default;");
      writer.Line("switch (result)");
      writer.Open();
      foreach (string exitPoint in submachine.ExitPoints)
      {
        writer.Line($"case {resultType}.ExitedVia_{exitPoint}:");
        writer.Indent();
        if (bound.Contains(exitPoint))
        {
          writer.Line($"if (!Fire{s.Name}ExitVia_{exitPoint}())");
          writer.Open();
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{s.Name}' left through exit point '{exitPoint}', but no transition bound to it with .ViaExit is enabled (UML 2.5.1 14.2.3.5).\");");
          writer.Close();
          writer.Blank();
          writer.Line("return;");
        }
        else
        {
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{s.Name}' left through exit point '{exitPoint}', which has no .ViaExit binding, so the transition has nowhere to go (SM018).\");");
        }

        writer.Outdent();
      }

      writer.Line($"case {resultType}.Completed:");
      writer.Indent();
      if (hasCompletion)
      {
        writer.Line($"Fire{s.Name}Completion();");
      }

      writer.Line("return;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  private static string EntryGuardName(StateModel state, int index) =>
    $"{state.Name}EntryGuard{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
}
