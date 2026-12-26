#region Purpose
// Emits the choice and junction pseudostates: the Select methods over their branch
// guards and EnterTarget.
#endregion
#region Design
// Guards, internal transitions, choice and junction, continued from
// machine-emitter.dispatch.cs:
// - junction (static, 14.2.3.7): `Select<Junction>(signal, out target, out branch)` evaluates the branch guards
//   while the group's guards are evaluated, before Exit_<source>; the transition is enabled only
//   when a branch is (or the junction has Else). Then exit, effect, enter target.
// - choice (dynamic, 14.2.3.7): exit and effect run first, then `Select<Choice>(signal)` evaluates
//   the branch guards against the context the effect may have changed and returns the target. No
//   true guard and no Else is ill formed: it throws (SM006 rejects that at compile time unless a
//   branch guard is the literal `true`). Several true guards throw, like a group (SM003 rejects a
//   literal-`true` branch beside another non-else branch, which would always throw when both hold).
// - `EnterTarget(state)` enters a target chosen at run time; emitted only when the machine has a
//   choice or junction.
//
// EmitPseudostates:
// A choice or junction is a vertex of the top region: enter the target from there.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitPseudostates(Writer writer, MachineModel machineModel, StateModel[] states, string state, string nameText, MachineHierarchy? machineHierarchy)
  {
    if (machineModel.PseudostatesEquatableArray.Length == 0)
    {
      return;
    }

    foreach (PseudostateModel pseudostateModel in machineModel.PseudostatesEquatableArray)
    {
      BranchModel[] branches = pseudostateModel.BranchesEquatableArray.ToArray();
      string name = InLiteral(pseudostateModel.Name);
      writer.Line($"// {pseudostateModel.KindName} \"{name}\": guards evaluated {(pseudostateModel.IsChoice ? "after exit and effect (dynamic)" : "before exit (static)")}, UML 2.5.1 14.2.3.7.");
      writer.Line(pseudostateModel.IsChoice
        ? $"private {state} Select{pseudostateModel.Identifier}({SignalType} signal)"
        : $"private bool Select{pseudostateModel.Identifier}({SignalType} signal, out {state} target, out int branch)");
      writer.Open();
      List<int> guarded = [];
      int elseBranch = -1;
      for (int i = 0; i < branches.Length; i++)
      {
        if (branches[i].IsElse)
        {
          elseBranch = i;
          continue;
        }

        guarded.Add(i);
        writer.Line($"bool enabled{i} = {CallTarget(branches[i].GuardActivityModel!, BranchGuardName(pseudostateModel, i))}(MachineContext, signal);");
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw {ConflictException(nameText, $"{pseudostateModel.KindName.ToLowerInvariant()} '{name}'", "its outgoing transitions")};");
        writer.Close();
      }

      if (guarded.Count > 0)
      {
        writer.Blank();
      }

      foreach (int i in guarded)
      {
        writer.Line($"if (enabled{i})");
        writer.Open();
        if (pseudostateModel.IsChoice)
        {
          writer.Line($"StepTransitions?.Add(new(\"{name}\", {i}, global::TimeWarp.Ramani.Uml.PseudostateKind.Choice));");
          writer.Line($"return {state}.{branches[i].Target};");
        }
        else
        {
          writer.Line($"branch = {i};");
          writer.Line($"target = {state}.{branches[i].Target};");
          writer.Line("return true;");
        }

        writer.Close();
        writer.Blank();
      }

      if (pseudostateModel.IsChoice)
      {
        if (elseBranch >= 0)
        {
          writer.Line($"StepTransitions?.Add(new(\"{name}\", {elseBranch}, global::TimeWarp.Ramani.Uml.PseudostateKind.Choice));");
        }

        writer.Line(elseBranch >= 0
          ? $"return {state}.{branches[elseBranch].Target};"
          : $"throw new global::System.InvalidOperationException(\"Machine '{nameText}': no guard of choice '{name}' holds and it has no else, so the model is ill formed (UML 2.5.1 14.2.3.7).\");");
      }
      else if (elseBranch >= 0)
      {
        writer.Line($"branch = {elseBranch};");
        writer.Line($"target = {state}.{branches[elseBranch].Target};");
        writer.Line("return true;");
      }
      else
      {
        writer.Line("branch = default;");
        writer.Line("target = default;");
        writer.Line("return false;");
      }

      writer.Close();
      writer.Blank();
    }

    HashSet<string> targets = new(machineModel.PseudostatesEquatableArray.SelectMany(static pseudostateModel => pseudostateModel.BranchesEquatableArray.Select(static branchModel => branchModel.Target)), StringComparer.Ordinal);
    writer.Line($"private void EnterTarget({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel stateModel in states.Where(stateModel => targets.Contains(stateModel.Name)))
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      if (machineHierarchy is null)
      {
        writer.Line($"Enter_{stateModel.Name}();");
      }
      else
      {
        EmitEnterPath(writer, machineHierarchy, from: null, stateModel.Name);
      }

      writer.Line("return;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a choice or junction target of machine '{nameText}'.\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static string JunctionIdentifier(MachineModel machineModel, string name) =>
    machineModel.PseudostatesEquatableArray.First(pseudostateModel => !pseudostateModel.IsChoice && pseudostateModel.Name == name).Identifier;

  private static string BranchGuardName(PseudostateModel pseudostateModel, int index) =>
    $"{pseudostateModel.Identifier}Branch{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}Guard";
}
