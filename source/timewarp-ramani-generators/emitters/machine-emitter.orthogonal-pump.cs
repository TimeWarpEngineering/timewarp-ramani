#region Purpose
// Emits the run-to-completion pump of a machine with an orthogonal state: Send, the
// step, completion events over every region, and deferral.
#endregion
#region Design
// Completion (14.2.3.8.3 with 14.2.3.6). A simple state with completion rows queues its completion
// event after its entry behavior. Entering a FinalState queues the parent's completion event only when
// every region of the parent then holds a FinalState (the parent "completes when all its orthogonal
// Regions have reached a FinalState"). Completion events run before the step is reported, as in 060-007.
//
// EmitOrthogonalPump:
// Send, the step and the pump: deferral, completion events and invariants, each emitted only when used.
//
// EmitOrthogonalWouldDefer:
// Plan takes the refusal out parameter when a state refuses explicitly. Dispatch
// defers before it refuses, so a holder still means the signal would be deferred.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalPump(Writer writer, MachineModel machineModel, string state, string nameText)
  {
    EmitPumpSend(writer, machineModel, state, nameText);
    EmitSettle(writer, machineModel, state, nameText);

    if (machineModel.HasDeferrals)
    {
      writer.Line("// The whole configuration, every region slot, compared with the one before the step.");
      writer.Line($"private bool IsSameConfiguration({state}?[] before)");
      writer.Open();
      writer.Line("for (int region = 0; region < RegionCount; region++)");
      writer.Open();
      writer.Line("if (!global::System.Nullable.Equals(before[region], ActiveIn[region]))");
      writer.Open();
      writer.Line("return false;");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasInvariants)
    {
      EmitOrthogonalInvariants(writer, machineModel, state, nameText);
    }

    if (machineModel.HasDeferrals)
    {
      EmitDeferralPump(writer, machineModel, machineModel.StatesEquatableArray.ToArray(), state, nameText, null);
    }
  }

  private static void EmitOrthogonalWouldDefer(Writer writer, MachineModel machineModel, string state)
  {
    writer.Line("// Whether the step would defer the signal: the same plan as Dispatch, guards only, no behavior.");
    writer.Line($"private bool WouldDefer({SignalType} signal, out {state} deferring)");
    writer.Open();
    writer.Line($"{state}[] leaves = ActiveLeaves();");
    string refusalOut = HasExplicitRefusals(machineModel) ? ", out _" : string.Empty;
    writer.Line($"int count = Plan(signal, leaves, new {state}[leaves.Length], new int[leaves.Length], out {state}? holder{refusalOut});");
    writer.Line("deferring = holder ?? default;");
    writer.Line("return count == 0 && holder is not null;");
    writer.Close();
    writer.Blank();
  }
}
