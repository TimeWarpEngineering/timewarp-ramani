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

  private static readonly MachineJournalOptions Options = new()
  {
    SignalPayloadOptions = JournalGateJsonContext.Default.Options,
    SignalReader = ReadSignal,
  };

  private static ISignal? ReadSignal(SignalRecord record) => record.TypeName switch
  {
    "RamaniJournalExamples.GateMerge" when record.Payload is JsonElement payload => payload.Deserialize(JournalGateJsonContext.Default.GateMerge),
    "RamaniJournalExamples.GateReached" => new GateReached(),
    _ => null,
  };

  private static async Task DeferEarlyMerge(IJournal journal, MachineJournalOptions options)
  {
    JournalGateMachine machine = new();
    MachineJournal<JournalGateContext> journaled = new(machine, journal, options);
    await journaled.StartAsync(new JournalGateContext());
    await journaled.SendAsync(new GateMerge(42));
    machine.Deferred.ShouldBe([new GateMerge(42)]);
  }

  private static async Task ParkAndMerge(IJournal journal)
  {
    JournalGateMachine machine = new();
    JournalGateContext context = new();
    MachineJournal<JournalGateContext> journaled = new(machine, journal, Options);
    (await journaled.RestoreAsync(context)).ShouldBeTrue();
    machine.Deferred.ShouldBe([new GateMerge(42)]);

    await journaled.SendAsync(new GateReached());

    context.Log.ShouldBe(["merge 42", "entry Merging"]);
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    IReadOnlyList<MachineJournalRow> rows = MachineJournalRow.Read(journal, "gate");
    rows[^2].Result.Signal!.TypeName.ShouldBe("RamaniJournalExamples.GateReached");
    rows[^2].Result.ActiveConfiguration.ActiveStates.ShouldBe(["Awaiting"]);
    rows[^1].Result.Signal!.TypeName.ShouldBe("RamaniJournalExamples.GateMerge");
    rows[^1].Result.Deferred.ShouldBeNull();
  }

  public static async Task InMemoryJournal_Should_RestoreTheDeferredRequestAndRunItWhenTheGateParks()
  {
    InMemoryJournal journal = new();
    await DeferEarlyMerge(journal, Options);

    MachineJournalRow last = MachineJournalRow.Read(journal, "gate")[^1];
    last.Result.Outcome.ShouldBe(MachineStepOutcome.Deferred);
    last.Result.Deferred.ShouldNotBeNull().ShouldHaveSingleItem().TypeName.ShouldBe("RamaniJournalExamples.GateMerge");
    await ParkAndMerge(journal);
  }

  public static async Task FileJournal_Should_RoundTripTheDeferredQueueAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await DeferEarlyMerge(new MachineFileJournal(path), Options);

      MachineFileJournal reopened = new(path);
      JsonElement deferred = reopened.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("deferred").EnumerateArray().ShouldHaveSingleItem();
      deferred.GetProperty("payload").GetProperty("Request").GetInt32().ShouldBe(42);
      await ParkAndMerge(reopened);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task RowWithDeferredSignals_Should_BeRefusedWithoutASignalReader()
  {
    InMemoryJournal journal = new();
    await DeferEarlyMerge(journal, Options);

    JournalGateMachine machine = new();
    MachineJournal<JournalGateContext> journaled = new(machine, journal, new MachineJournalOptions { SignalPayloadOptions = JournalGateJsonContext.Default.Options });

    InvalidOperationException refusal = await Should.ThrowAsync<InvalidOperationException>(() => journaled.RestoreAsync(new JournalGateContext()));

    refusal.Message.ShouldContain("SignalReader is not set");
    machine.IsStarted.ShouldBeFalse();
  }

  public static async Task HandledViolation_Should_BeJournaledWithItsStep()
  {
    InMemoryJournal journal = new();
    JournalGateMachine machine = new();
    JournalGateContext context = new();
    MachineJournal<JournalGateContext> journaled = new(machine, journal, Options);
    await journaled.StartAsync(context);
    await journaled.SendAsync(new GateReached());

    context.WorktreeExists = false;
    await journaled.SendAsync(new GateMerge(7));

    MachineJournalRow last = MachineJournalRow.Read(journal, "gate")[^1];
    last.Result.ActiveConfiguration.ActiveStates.ShouldBe(["Refused"]);
    last.Result.Outcome.ShouldBe(MachineStepOutcome.Ignored);
    last.Result.Violations.ShouldBe([new ViolationRecord("Awaiting", "WorktreeExists")]);
    MachineJournalRow.Read(journal, "gate")[0].Result.Violations.ShouldBeNull();
  }
}
