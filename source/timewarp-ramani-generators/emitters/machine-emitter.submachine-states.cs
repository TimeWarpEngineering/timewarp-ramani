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

  private static void EmitSubmachineFields(Writer writer, MachineModel machineModel)
  {
    if (machineModel.HasSubmachineProtocol)
    {
      writer.Line("private SubmachineResult? SubmachineExit;");
    }

    foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.IsSubmachineState))
    {
      string type = stateModel.SubmachineModel!.TypeName;
      writer.Line($"private readonly {type} {stateModel.Name}Submachine = new();");
      writer.Line($"private {type}.SubmachineResult {stateModel.Name}SubmachineResult;");
    }
  }

  private static void EmitSubmachineSendCheck(Writer writer, MachineModel machineModel, string nameText)
  {
    if (!machineModel.HasSubmachineProtocol)
    {
      return;
    }

    writer.Line("if (IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' runs as a submachine; send the signal to its containing machine, which dispatches it here first (UML 2.5.1 14.2.3.4.7).\");");
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestoreSubmachines(Writer writer, MachineModel machineModel, string configuration, string leaf, string context)
  {
    StateModel[] submachineStates = machineModel.StatesEquatableArray.Where(static stateModel => stateModel.IsSubmachineState).ToArray();
    if (submachineStates.Length == 0)
    {
      return;
    }

    string state = machineModel.StateTypeName;
    foreach (StateModel stateModel in submachineStates)
    {
      writer.Line($"{SubmachineSlotType}? {Camel(stateModel.Name)}SubmachineSlot = null;");
    }

    writer.Line($"foreach ({SubmachineSlotType} slot in {configuration}.Submachines ?? global::System.Array.Empty<{SubmachineSlotType}>())");
    writer.Open();
    writer.Line("switch (slot.State)");
    writer.Open();
    foreach (StateModel stateModel in submachineStates)
    {
      string local = $"{Camel(stateModel.Name)}SubmachineSlot";
      writer.Line($"case \"{stateModel.Name}\" when {leaf} == {state}.{stateModel.Name} && {local} is null:");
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
    foreach (StateModel stateModel in submachineStates)
    {
      string local = $"{Camel(stateModel.Name)}SubmachineSlot";
      writer.Line($"if ({leaf} == {state}.{stateModel.Name} && {local} is null)");
      writer.Open();
      writer.Line($"throw new {NotValidType}(MachineName, {configuration}, \"submachine state '{stateModel.Name}' is active, but the configuration holds no configuration of its submachine\");");
      writer.Close();
      writer.Blank();
      writer.Line($"if ({local} is not null)");
      writer.Open();
      writer.Line($"{stateModel.Name}Submachine.RestoreAsSubmachine({local}.MachineConfiguration, {context});");
      writer.Close();
      writer.Blank();
    }
  }

  private static void EmitSubmachineStates(Writer writer, MachineModel machineModel, string state, string nameText)
  {
    StateModel[] submachineStates = machineModel.StatesEquatableArray.Where(static stateModel => stateModel.IsSubmachineState).ToArray();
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
    foreach (StateModel stateModel in submachineStates)
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      writer.Line($"return Take{stateModel.Name}Submachine({stateModel.Name}Submachine.DispatchAsSubmachine(signal), out refusal);");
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

    foreach (StateModel stateModel in submachineStates)
    {
      string resultType = $"{stateModel.SubmachineModel!.TypeName}.SubmachineResult";
      writer.Line($"private bool Take{stateModel.Name}Submachine({resultType} result, out string? refusal)");
      writer.Open();
      writer.Line($"if (result == {resultType}.Refused)");
      writer.Open();
      writer.Line($"refusal = {stateModel.Name}Submachine.SubmachineRefusal ?? string.Empty;");
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
      writer.Line("refusal = null;");
      writer.Line($"return Settle{stateModel.Name}Submachine(result);");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"private {SubmachineSlotType}[]? SubmachineSlots()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{SubmachineSlotType}>? slots = null;");
    foreach (StateModel stateModel in submachineStates)
    {
      writer.Line($"if ({stateModel.Name}Submachine.IsSubmachine && IsActive({state}.{stateModel.Name}))");
      writer.Open();
      writer.Line($"(slots ??= new()).Add(new {SubmachineSlotType}(\"{stateModel.Name}\", {stateModel.Name}Submachine.MachineConfiguration));");
      writer.Close();
      writer.Blank();
    }

    writer.Line("return slots?.ToArray();");
    writer.Close();
    writer.Blank();

    foreach (StateModel stateModel in submachineStates)
    {
      SubmachineModel submachineModel = stateModel.SubmachineModel!;
      string resultType = $"{submachineModel.TypeName}.SubmachineResult";
      EntryReferenceModel[] references = submachineModel.EntriesEquatableArray.ToArray();
      writer.Line($"// Enters the submachine of {stateModel.Name}: through the entry point whose reference guard holds, else the");
      writer.Line("// unguarded reference, else by default entry (UML 2.5.1 14.2.3.4.7, 14.2.3.5).");
      writer.Line($"private void EnterSubmachine_{stateModel.Name}()");
      writer.Open();
      List<int> guarded = [];
      int unguarded = -1;
      for (int i = 0; i < references.Length; i++)
      {
        if (references[i].GuardActivityModel is ActivityModel guardActivityModel)
        {
          guarded.Add(i);
          writer.Line($"bool enabled{i} = {CallTarget(guardActivityModel, EntryGuardName(stateModel, i))}(MachineContext);");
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
        writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': in submachine state '{stateModel.Name}', more than one entry reference guard holds. Guards of entry references must be mutually exclusive; Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4).\");");
        writer.Close();
        writer.Blank();
      }

      string fallback = unguarded >= 0
        ? $"{stateModel.Name}Submachine.EnterVia_{references[unguarded].Name}(MachineContext)"
        : $"{stateModel.Name}Submachine.EnterDefault(MachineContext)";
      string choice = fallback;
      for (int g = guarded.Count - 1; g >= 0; g--)
      {
        int i = guarded[g];
        choice = $"enabled{i} ? {stateModel.Name}Submachine.EnterVia_{references[i].Name}(MachineContext) : {choice}";
      }

      writer.Line($"{resultType} result = {choice};");
      writer.Line($"Settle{stateModel.Name}Submachine(result);");
      writer.Close();
      writer.Blank();

      writer.Line($"private bool Settle{stateModel.Name}Submachine({resultType} result)");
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
      writer.Line($"{stateModel.Name}SubmachineResult = result;");
      writer.Line($"CompletionPool.Enqueue({state}.{stateModel.Name});");
      writer.Line("return true;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();

      bool hasCompletion = machineModel.TransitionsEquatableArray.Any(transitionModel => transitionModel.IsCompletion && transitionModel.Source == stateModel.Name);
      HashSet<string> bound = new(machineModel.TransitionsEquatableArray.Where(transitionModel => transitionModel.Source == stateModel.Name && transitionModel.IsViaExit).Select(static transitionModel => transitionModel.ViaExitPoint!), StringComparer.Ordinal);
      writer.Line($"// The submachine of {stateModel.Name} left through an exit point: the transition bound to it (14.2.3.5). Or it");
      writer.Line("// completed: the submachine state's completion transitions (14.2.3.4.7, 14.2.3.8.3).");
      writer.Line($"private void Fire{stateModel.Name}Submachine()");
      writer.Open();
      writer.Line($"{resultType} result = {stateModel.Name}SubmachineResult;");
      writer.Line($"{stateModel.Name}SubmachineResult = default;");
      writer.Line("switch (result)");
      writer.Open();
      foreach (string exitPoint in submachineModel.ExitPointsEquatableArray)
      {
        writer.Line($"case {resultType}.ExitedVia_{exitPoint}:");
        writer.Indent();
        if (bound.Contains(exitPoint))
        {
          writer.Line($"if (!Fire{stateModel.Name}ExitVia_{exitPoint}())");
          writer.Open();
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{stateModel.Name}' left through exit point '{exitPoint}', but no transition bound to it with .ViaExit is enabled (UML 2.5.1 14.2.3.5).\");");
          writer.Close();
          writer.Blank();
          writer.Line("return;");
        }
        else
        {
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{stateModel.Name}' left through exit point '{exitPoint}', which has no .ViaExit binding, so the transition has nowhere to go (SM018).\");");
        }

        writer.Outdent();
      }

      writer.Line($"case {resultType}.Completed:");
      writer.Indent();
      if (hasCompletion)
      {
        writer.Line($"Fire{stateModel.Name}Completion();");
      }

      writer.Line("return;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  private static string EntryGuardName(StateModel stateModel, int index) =>
    $"{stateModel.Name}EntryGuard{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
}
