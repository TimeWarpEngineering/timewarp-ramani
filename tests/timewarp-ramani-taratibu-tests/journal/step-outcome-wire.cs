#region Purpose
// Task 008: the journal row's wire form for the Ignored and Refused outcomes.
#endregion
#region Design
// MachineStepOutcome.Discarded was renamed Ignored in task 008, and its wire name stayed "Discarded"
// (JsonStringEnumMemberName), so a row a journal holds from before the rename reads back, and a new
// Ignored row hashes as it did. Reason is written only on a Refused row.
#endregion

namespace RamaniJournalTests;

[TestTag("Journal")]
public class StepOutcomeWire_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StepOutcomeWire_Given_>();

  public static async Task IgnoredRow_Should_KeepTheDiscardedWireNameBothWays()
  {
    MachineStepResult ignoredMachineStepResult = new("abc", SignalRecord: null, new MachineConfiguration(["Idle"]), MachineStepOutcome.Ignored);

    string json = JsonSerializer.Serialize(ignoredMachineStepResult, MachineJournalJsonContext.Default.MachineStepResult);

    json.ShouldBe("""{"definitionHash":"abc","activeConfiguration":{"activeStates":["Idle"],"history":[]},"outcome":"Discarded"}""");
    JsonSerializer.Deserialize(json, MachineJournalJsonContext.Default.MachineStepResult).ShouldNotBeNull()
      .MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    await Task.CompletedTask;
  }

  public static async Task RefusedRow_Should_CarryTheReason()
  {
    MachineStepResult refusedMachineStepResult = new("abc", SignalRecord: null, new MachineConfiguration(["Idle"]), MachineStepOutcome.Refused, Reason: "not running");

    string json = JsonSerializer.Serialize(refusedMachineStepResult, MachineJournalJsonContext.Default.MachineStepResult);

    json.ShouldContain("\"outcome\":\"Refused\"");
    json.ShouldContain("\"reason\":\"not running\"");
    MachineStepResult backMachineStepResult = JsonSerializer.Deserialize(json, MachineJournalJsonContext.Default.MachineStepResult).ShouldNotBeNull();
    backMachineStepResult.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    backMachineStepResult.Reason.ShouldBe("not running");
    await Task.CompletedTask;
  }
}
