#region Purpose
// Emits the private static behavior methods (entry, exit, effect, guard) copied from the chain,
// and the call target of each.
#endregion

#region Design
// EmitBehaviorMethods:
// The private static methods that hold the author's lambda bodies, in a fixed order: state behaviors,
// transition guards and effects, invariants, branch guards, entry reference guards.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitBehaviorMethods(Writer writer, MachineModel model, StateModel[] states, TransitionModel[] transitions, TriggerModel[] triggers, string context)
  {
    foreach (StateModel s in states)
    {
      EmitBehaviorMethod(writer, s.Entry, $"{s.Name}EntryBehavior", [context]);
      EmitBehaviorMethod(writer, s.Exit, $"{s.Name}ExitBehavior", [context]);
      if (s.DoActivity is DoActivityModel doActivity)
      {
        string task = doActivity.ResultTypeName is string resultType ? $"{TaskType}<{resultType}>" : TaskType;
        EmitBehaviorMethod(writer, doActivity.Activity, $"{s.Name}DoActivity", [context, CancellationTokenType], task);
        if (doActivity.ResultTypeName is string result)
        {
          EmitBehaviorMethod(writer, doActivity.Result, $"{s.Name}DoResult", [context, result]);
        }
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions))
    {
      TransitionModel[] rows = group.ToArray();
      if (group.Key.TriggerId < 0)
      {
        for (int i = 0; i < rows.Length; i++)
        {
          EmitBehaviorMethod(writer, rows[i].Guard, CompletionMemberName(rows, i, "Guard"), [context], "bool");
          EmitBehaviorMethod(writer, rows[i].Effect, CompletionMemberName(rows, i, "Effect"), [context]);
        }

        continue;
      }

      TriggerModel trigger = triggers[group.Key.TriggerId];
      for (int i = 0; i < rows.Length; i++)
      {
        EmitBehaviorMethod(writer, rows[i].Guard, MemberName(rows, i, trigger, "Guard"), [context, trigger.SignalTypeName], "bool");
        EmitBehaviorMethod(writer, rows[i].Effect, MemberName(rows, i, trigger, "Effect"), [context, trigger.SignalTypeName]);
      }
    }

    foreach (StateModel s in states)
    {
      InvariantModel[] invariants = s.Invariants.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        EmitBehaviorMethod(writer, invariants[i].Condition, InvariantMemberName(s, i), [context], "bool");
      }
    }

    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      BranchModel[] branches = pseudostate.Branches.ToArray();
      for (int i = 0; i < branches.Length; i++)
      {
        EmitBehaviorMethod(writer, branches[i].Guard, BranchGuardName(pseudostate, i), [context, SignalType], "bool");
      }
    }

    foreach (StateModel s in states.Where(static s => s.IsSubmachineState))
    {
      EntryReferenceModel[] references = s.Submachine!.Entries.ToArray();
      for (int i = 0; i < references.Length; i++)
      {
        EmitBehaviorMethod(writer, references[i].Guard, EntryGuardName(s, i), [context], "bool");
      }
    }

    writer.TrimTrailingBlank();
  }

  private static void EmitBehaviorMethod(Writer writer, ActivityModel? activity, string methodName, string[] parameterTypes, string returnType = "void")
  {
    if (activity is not { Form: ActivityForm.Lambda } lambda)
    {
      return;
    }

    string[] names = lambda.ParameterNames.ToArray();
    string parameters = string.Join(", ", parameterTypes.Select((type, i) => $"{type} {(i < names.Length ? names[i] : $"unused{i}")}"));
    string modifiers = lambda.IsAsync ? "private static async" : "private static";
    if (lambda.IsExpressionBody)
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters}) => {lambda.Body};");
    }
    else
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters})");
      writer.Block(lambda.Body!);
    }

    writer.Blank();
  }

  private static string CallTarget(ActivityModel activity, string generatedName) =>
    activity.Form == ActivityForm.MethodGroup ? activity.MethodName! : generatedName;
}
