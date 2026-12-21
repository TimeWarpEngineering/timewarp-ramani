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
  private static void EmitBehaviorMethods(Writer writer, MachineModel machineModel, StateModel[] states, TransitionModel[] transitions, TriggerModel[] triggers, string context)
  {
    foreach (StateModel stateModel in states)
    {
      EmitBehaviorMethod(writer, stateModel.EntryActivityModel, $"{stateModel.Name}EntryBehavior", [context]);
      EmitBehaviorMethod(writer, stateModel.ExitActivityModel, $"{stateModel.Name}ExitBehavior", [context]);
      if (stateModel.DoActivityModel is DoActivityModel doActivityModel)
      {
        string task = doActivityModel.ResultTypeName is string resultType ? $"{TaskType}<{resultType}>" : TaskType;
        EmitBehaviorMethod(writer, doActivityModel.ActivityModel, $"{stateModel.Name}DoActivity", [context, CancellationTokenType], task);
        if (doActivityModel.ResultTypeName is string result)
        {
          EmitBehaviorMethod(writer, doActivityModel.ResultActivityModel, $"{stateModel.Name}DoResult", [context, result]);
        }
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(transitions))
    {
      TransitionModel[] rows = groupGrouping.ToArray();
      if (groupGrouping.Key.TriggerId < 0)
      {
        for (int i = 0; i < rows.Length; i++)
        {
          EmitBehaviorMethod(writer, rows[i].GuardActivityModel, CompletionMemberName(rows, i, "Guard"), [context], "bool");
          EmitBehaviorMethod(writer, rows[i].EffectActivityModel, CompletionMemberName(rows, i, "Effect"), [context]);
        }

        continue;
      }

      TriggerModel triggerModel = triggers[groupGrouping.Key.TriggerId];
      for (int i = 0; i < rows.Length; i++)
      {
        EmitBehaviorMethod(writer, rows[i].GuardActivityModel, MemberName(rows, i, triggerModel, "Guard"), [context, triggerModel.SignalTypeName], "bool");
        EmitBehaviorMethod(writer, rows[i].EffectActivityModel, MemberName(rows, i, triggerModel, "Effect"), [context, triggerModel.SignalTypeName]);
      }
    }

    foreach (StateModel stateModel in states)
    {
      InvariantModel[] invariants = stateModel.InvariantsEquatableArray.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        EmitBehaviorMethod(writer, invariants[i].ConditionActivityModel, InvariantMemberName(stateModel, i), [context], "bool");
      }
    }

    foreach (PseudostateModel pseudostateModel in machineModel.PseudostatesEquatableArray)
    {
      BranchModel[] branches = pseudostateModel.BranchesEquatableArray.ToArray();
      for (int i = 0; i < branches.Length; i++)
      {
        EmitBehaviorMethod(writer, branches[i].GuardActivityModel, BranchGuardName(pseudostateModel, i), [context, SignalType], "bool");
      }
    }

    foreach (StateModel stateModel in states.Where(static stateModel => stateModel.IsSubmachineState))
    {
      EntryReferenceModel[] references = stateModel.SubmachineModel!.EntriesEquatableArray.ToArray();
      for (int i = 0; i < references.Length; i++)
      {
        EmitBehaviorMethod(writer, references[i].GuardActivityModel, EntryGuardName(stateModel, i), [context], "bool");
      }
    }

    writer.TrimTrailingBlank();
  }

  private static void EmitBehaviorMethod(Writer writer, ActivityModel? activityModel, string methodName, string[] parameterTypes, string returnType = "void")
  {
    if (activityModel is not { ActivityForm: ActivityForm.Lambda } lambdaActivityModel)
    {
      return;
    }

    string[] names = lambdaActivityModel.ParameterNamesEquatableArray.ToArray();
    string parameters = string.Join(", ", parameterTypes.Select((type, i) => $"{type} {(i < names.Length ? names[i] : $"unused{i}")}"));
    string modifiers = lambdaActivityModel.IsAsync ? "private static async" : "private static";
    if (lambdaActivityModel.IsExpressionBody)
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters}) => {lambdaActivityModel.Body};");
    }
    else
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters})");
      writer.Block(lambdaActivityModel.Body!);
    }

    writer.Blank();
  }

  private static string CallTarget(ActivityModel activityModel, string generatedName) =>
    activityModel.ActivityForm == ActivityForm.MethodGroup ? activityModel.MethodName! : generatedName;
}
