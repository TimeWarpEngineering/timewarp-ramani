#region Purpose
// Emits the choice and junction pseudostates (060-004): the Select methods over their branch
// guards and EnterTarget.
#endregion
#region Design
// Guards, internal transitions, choice and junction (060-004), continued from
// machine-emitter.dispatch.cs:
// - junction (static, 14.2.3.7): `Select<Junction>(signal, out target)` evaluates the branch guards
//   while the group's guards are evaluated, before Exit_<source>; the transition is enabled only
//   when a branch is (or the junction has Else). Then exit, effect, enter target.
// - choice (dynamic, 14.2.3.7): exit and effect run first, then `Select<Choice>(signal)` evaluates
//   the branch guards against the context the effect may have changed and returns the target. No
//   true guard and no Else is ill formed: it throws (SM006 rejects that at compile time unless a
//   branch guard is the literal `true`). Several true guards throw, like a group (SM003 rejects a
//   literal-`true` branch beside another non-else branch, which would always throw when both hold).
// - `EnterTarget(state)` enters a target chosen at run time; emitted only when the machine has a
//   choice or junction.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitPseudostates(Writer writer, MachineModel model, StateModel[] states, string state, string nameText, MachineHierarchy? hierarchy)
  {
    if (model.Pseudostates.Length == 0)
    {
      return;
    }

    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      BranchModel[] branches = pseudostate.Branches.ToArray();
      string name = InLiteral(pseudostate.Name);
      writer.Line($"// {pseudostate.KindName} \"{name}\": guards evaluated {(pseudostate.IsChoice ? "after exit and effect (dynamic)" : "before exit (static)")}, UML 2.5.1 14.2.3.7.");
      writer.Line(pseudostate.IsChoice
        ? $"private {state} Select{pseudostate.Identifier}({SignalType} signal)"
        : $"private bool Select{pseudostate.Identifier}({SignalType} signal, out {state} target)");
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
        writer.Line($"bool enabled{i} = {CallTarget(branches[i].Guard!, BranchGuardName(pseudostate, i))}(MachineContext, signal);");
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw {ConflictException(nameText, $"{pseudostate.KindName.ToLowerInvariant()} '{name}'", "its outgoing transitions")};");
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
        if (pseudostate.IsChoice)
        {
          writer.Line($"return {state}.{branches[i].Target};");
        }
        else
        {
          writer.Line($"target = {state}.{branches[i].Target};");
          writer.Line("return true;");
        }

        writer.Close();
        writer.Blank();
      }

      if (pseudostate.IsChoice)
      {
        writer.Line(elseBranch >= 0
          ? $"return {state}.{branches[elseBranch].Target};"
          : $"throw new global::System.InvalidOperationException(\"Machine '{nameText}': no guard of choice '{name}' holds and it has no else, so the model is ill formed (UML 2.5.1 14.2.3.7).\");");
      }
      else if (elseBranch >= 0)
      {
        writer.Line($"target = {state}.{branches[elseBranch].Target};");
        writer.Line("return true;");
      }
      else
      {
        writer.Line("target = default;");
        writer.Line("return false;");
      }

      writer.Close();
      writer.Blank();
    }

    HashSet<string> targets = new(model.Pseudostates.SelectMany(static p => p.Branches.Select(static b => b.Target)), StringComparer.Ordinal);
    writer.Line($"private void EnterTarget({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in states.Where(s => targets.Contains(s.Name)))
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      if (hierarchy is null)
      {
        writer.Line($"Enter_{s.Name}();");
      }
      else
      {
        // A choice or junction is a vertex of the top region: enter the target from there.
        EmitEnterPath(writer, hierarchy, from: null, s.Name);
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

  private static string JunctionIdentifier(MachineModel model, string name) =>
    model.Pseudostates.First(pseudostate => !pseudostate.IsChoice && pseudostate.Name == name).Identifier;

  private static string BranchGuardName(PseudostateModel pseudostate, int index) =>
    $"{pseudostate.Identifier}Branch{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}Guard";
}
