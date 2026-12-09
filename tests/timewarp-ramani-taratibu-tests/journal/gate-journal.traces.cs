#region Purpose
// 060-007 with 060-005: the deferred queue and handled invariant violations are part of the journal.
// An early merge request is deferred, the process ends, a new process restores from the journal (in
// memory and from a file) and the gate parks, which releases and runs the request.
#endregion
#region Design
// Each row stores the deferred queue after its step as SignalRecords (`deferred` in the JSON
// contract, with the payload from the host's contract) and rebuilds it on restore through
// MachineJournalOptions.SignalReader. A row with deferred signals and no reader is refused: dropping an
// accepted request silently is the failure the deferral exists to prevent. A handled violation is a
// `violations` entry on its step's row. Rows without either serialize exactly as before (null members
// are omitted), so earlier result hashes are unchanged.
//
// ReadSignal:
// The host's reader: type name to its source-generated contract, no reflection.
//
// HandledViolation_Should_BeJournaledWithItsStep:
// The worktree drifted while parked: the next step finds the violation before it dispatches
// GateMerge, which then meets Refused and is discarded.
#endregion

using RamaniJournalExamples;

namespace RamaniJournalTests;

[TestTag("Journal")]
public class GateJournal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<GateJournal_Given_>();

  private static readonly MachineJournalOptions MachineJournalOptions = new()
  {
    SignalPayloadJsonSerializerOptions = JournalGateJsonContext.Default.Options,
    SignalReader = ReadSignal,
  };

  private static ISignal? ReadSignal(SignalRecord signalRecord) => signalRecord.TypeName switch
  {
    "RamaniJournalExamples.GateMerge" when signalRecord.Payload is JsonElement payload => payload.Deserialize(JournalGateJsonContext.Default.GateMerge),
    "RamaniJournalExamples.GateReached" => new GateReached(),
    _ => null,
  };

  private static async Task DeferEarlyMerge(IJournal journal, MachineJournalOptions machineJournalOptions)
  {
    JournalGateMachine journalGateMachine = new();
    MachineJournal<JournalGateContext> journaledMachineJournal = new(journalGateMachine, journal, machineJournalOptions);
    await journaledMachineJournal.StartAsync(new JournalGateContext());
    await journaledMachineJournal.SendAsync(new GateMerge(42));
    journalGateMachine.Deferred.ShouldBe([new GateMerge(42)]);
  }

  private static async Task ParkAndMerge(IJournal journal)
  {
    JournalGateMachine journalGateMachine = new();
    JournalGateContext journalGateContext = new();
    MachineJournal<JournalGateContext> journaledMachineJournal = new(journalGateMachine, journal, MachineJournalOptions);
    (await journaledMachineJournal.RestoreAsync(journalGateContext)).ShouldBeTrue();
    journalGateMachine.Deferred.ShouldBe([new GateMerge(42)]);

    await journaledMachineJournal.SendAsync(new GateReached());

    journalGateContext.Log.ShouldBe(["merge 42", "entry Merging"]);
    journalGateMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    IReadOnlyList<MachineJournalRow> rows = MachineJournalRow.Read(journal, "gate");
    rows[^2].MachineStepResult.SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.GateReached");
    rows[^2].MachineStepResult.ActiveMachineConfiguration.ActiveStates.ShouldBe(["Awaiting"]);
    rows[^1].MachineStepResult.SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.GateMerge");
    rows[^1].MachineStepResult.Deferred.ShouldBeNull();
  }

  public static async Task InMemoryJournal_Should_RestoreTheDeferredRequestAndRunItWhenTheGateParks()
  {
    InMemoryJournal inMemoryJournal = new();
    await DeferEarlyMerge(inMemoryJournal, MachineJournalOptions);

    MachineJournalRow lastMachineJournalRow = MachineJournalRow.Read(inMemoryJournal, "gate")[^1];
    lastMachineJournalRow.MachineStepResult.MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);
    lastMachineJournalRow.MachineStepResult.Deferred.ShouldNotBeNull().ShouldHaveSingleItem().TypeName.ShouldBe("RamaniJournalExamples.GateMerge");
    await ParkAndMerge(inMemoryJournal);
  }

  public static async Task FileJournal_Should_RoundTripTheDeferredQueueAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await DeferEarlyMerge(new MachineFileJournal(path), MachineJournalOptions);

      MachineFileJournal reopenedMachineFileJournal = new(path);
      JsonElement deferred = reopenedMachineFileJournal.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("deferred").EnumerateArray().ShouldHaveSingleItem();
      deferred.GetProperty("payload").GetProperty("Request").GetInt32().ShouldBe(42);
      await ParkAndMerge(reopenedMachineFileJournal);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task RowWithDeferredSignals_Should_BeRefusedWithoutASignalReader()
  {
    InMemoryJournal inMemoryJournal = new();
    await DeferEarlyMerge(inMemoryJournal, MachineJournalOptions);

    JournalGateMachine journalGateMachine = new();
    MachineJournal<JournalGateContext> journaledMachineJournal = new(journalGateMachine, inMemoryJournal, new MachineJournalOptions { SignalPayloadJsonSerializerOptions = JournalGateJsonContext.Default.Options });

    InvalidOperationException refusalInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(() => journaledMachineJournal.RestoreAsync(new JournalGateContext()));

    refusalInvalidOperationException.Message.ShouldContain("SignalReader is not set");
    journalGateMachine.IsStarted.ShouldBeFalse();
  }

  public static async Task HandledViolation_Should_BeJournaledWithItsStep()
  {
    InMemoryJournal inMemoryJournal = new();
    JournalGateMachine journalGateMachine = new();
    JournalGateContext journalGateContext = new();
    MachineJournal<JournalGateContext> journaledMachineJournal = new(journalGateMachine, inMemoryJournal, MachineJournalOptions);
    await journaledMachineJournal.StartAsync(journalGateContext);
    await journaledMachineJournal.SendAsync(new GateReached());

    journalGateContext.WorktreeExists = false;
    await journaledMachineJournal.SendAsync(new GateMerge(7));

    MachineJournalRow lastMachineJournalRow = MachineJournalRow.Read(inMemoryJournal, "gate")[^1];
    lastMachineJournalRow.MachineStepResult.ActiveMachineConfiguration.ActiveStates.ShouldBe(["Refused"]);
    lastMachineJournalRow.MachineStepResult.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    lastMachineJournalRow.MachineStepResult.Violations.ShouldBe([new ViolationRecord("Awaiting", "WorktreeExists")]);
    MachineJournalRow.Read(inMemoryJournal, "gate")[0].MachineStepResult.Violations.ShouldBeNull();
  }
}
