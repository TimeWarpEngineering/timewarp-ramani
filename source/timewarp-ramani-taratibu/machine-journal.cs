#region Purpose
// Journals each run-to-completion step of a Ramani machine through a Taratibu IJournal, and restores
// the machine from the journal without replaying any behavior.
#endregion
#region Design
// 060-005. IJournal is used unchanged: Entries and AppendAsync.
//
// Placement (decided): a third project, TimeWarp.Ramani.Taratibu, references both libraries.
// TimeWarp.Ramani keeps no Taratibu reference, so a host that only needs a state machine takes no
// workflow package (parent draft, Packaging). The core contract this adapter drives is Ramani's own:
// IRestorableMachine, MachineStep, MachineSnapshot. Rejected: the adapter inside TimeWarp.Ramani,
// which would make every Ramani consumer reference Taratibu for an optional feature.
//
// Rows (one per completed step): NodeId machine:<name>:step:<n>, Kind Compute, NestPath from the
// options, Result a MachineStepResult. EventId, Timestamp, ResultHash and PreviousEntryHash are
// filled as RoutineHost fills them: EventId is the journal's 1-based append order (Entries.Count + 1),
// Timestamp comes from the options' TimeProvider, ResultHash is ProvenanceHash.Sha256Hex over the
// source-generated contract, PreviousEntryHash is ProvenanceHash.EntrySha256Hex of the last entry.
// Step 0 is the Started row, so "never started" (no rows) differs from "started and waiting". Every
// signal the machine dispatches gets a row (Taken, Ignored or Refused), so n is the count of signals
// dispatched. A step that throws gets no row, as RoutineHost does not journal a failed node.
// Unique (NestPath, NodeId) per step, so InMemoryJournal accepts every row.
//
// Write order: the machine reports steps synchronously to a buffer (IMachineStepObserver); SendAsync
// appends them after Send returns, also when Send throws (the steps before the failing one did
// complete). So a row is written after its step's behaviors ran, as IJournal's "append after the
// host slot returns". Crash window (example.md): a process that dies after a step's behaviors and
// before its row restores the previous configuration, and the host sends the signal again, so
// behaviors with external effects must be idempotent. A two-phase intent/done row is a follow-up.
// Send signals through SendAsync: a signal sent with machine.Send directly is journaled on the next
// SendAsync or FlushAsync, not before.
//
// Failed append (060-005 review M1): FlushAsync reads the head step without removing it, and removes
// it and advances NextStep only after AppendAsync returns. When AppendAsync throws or the token is
// cancelled, the completed step stays at the head of the buffer under the same number, and the
// exception propagates. The next FlushAsync (or the flush at the end of the next SendAsync, which
// writes pending steps before the new ones) appends that same step as the same
// machine:<name>:step:<n> row, so restore never sees a gap from a failed write.
//
// Restore: reads this machine's rows (MachineJournalRow.Read: ordered by n, 0..k, no gap), checks
// every row's definition hash against the running build (a mixed history is refused too, example.md
// case 3), then calls machine.Restore with the last row's configuration. No entry, exit or effect
// behavior runs, nothing is appended, and guards are not re-evaluated (UML 2.5.1 14.2.3.4.5: entry
// runs when a state is entered; a restored state was already active). The next row is step k+1.
//
// Stored configuration versus derived state (decided): restore trusts the journal. The journal is
// the machine's own history, and UML asks for the active configuration to be restored exactly. A
// host that also derives the same facts from other stores (ganda's TaskPhase.Read) reconciles after
// restore by sending a signal that carries the derived facts (as 060-004 puts external facts in
// signals); that signal is a normal journaled step, so the reconciliation is in the history.
// Rejected: re-deriving on restore (the journal would be a cache, and Ramani would need a host
// derive function); refusing on mismatch (a failed push leaves the journal ahead of the board, and
// refusing would block the one move that repairs it).
//
// Deferred queue: each row stores the deferred queue after its step, in full, as
// SignalRecords written with the host's payload contract. Restore rebuilds each one with
// MachineJournalOptions.SignalReader and passes them in the snapshot; the machine holds them deferred
// and releases them at its next Send, because the row is written before the step's release. A row
// with deferred signals and no reader (or one the reader cannot rebuild) is refused: an accepted
// request is never dropped silently. A step's invariant violations are stored as ViolationRecords,
// so a handled violation is in the history (example.md: typed, journaled violation events).
//
// Not here (Taratibu follow-ups, 060-005 Results): a dedicated step NodeKind, a stream or run id on
// JournalEntry, a durable file journal in Taratibu. Do not run JournalConformance on a machine
// journal: these rows are not routine IR nodes.
//
// MachineJournal:
// Journals the steps of one machine instance through an IJournal and restores it.
//
// MachineJournal constructor:
// Attaches a journal to machine. The machine's step observer is set to this journal.
//
// NextStep:
// Gets the step number the next appended row will have.
//
// PendingStepCount:
// Gets the number of completed steps that have no row yet (a failed append, or a direct Send).
//
// StartAsync:
// Starts the machine and appends the Started row (step 0) and any steps run during Start.
//
// RestoreAsync:
// Restores the machine from the last journaled step without running any behavior.
//
// StartOrRestoreAsync:
// Restores the machine when the journal has rows for it; otherwise starts it.
//
// SendAsync:
// Sends a signal and appends a row for every step it completed, including signals sent by
// behaviors.
//
// FlushAsync:
// Appends every completed step that has no row yet: a step whose append failed or was cancelled,
// or a signal sent with the machine's Send directly. Steps keep their numbers and are written in
// order.
// Remove the step only after the append returns: a failed append keeps it for the next flush.
#endregion

namespace TimeWarp.Ramani.Taratibu;

public sealed class MachineJournal<TContext>
{
  private readonly IRestorableMachine<TContext> RestorableMachine;
  private readonly IJournal Journal;
  private readonly MachineJournalOptions MachineJournalOptions;
  private readonly StepBuffer ObservedStepBuffer = new();

  public MachineJournal(IRestorableMachine<TContext> restorableMachine, IJournal journal, MachineJournalOptions? machineJournalOptions = null)
  {
    ArgumentNullException.ThrowIfNull(restorableMachine);
    ArgumentNullException.ThrowIfNull(journal);
    if (restorableMachine.IsStarted)
    {
      throw new InvalidOperationException($"Machine '{restorableMachine.Name}' is already started. Attach the journal before Start or Restore.");
    }

    if (restorableMachine.MachineStepObserver is not null)
    {
      throw new InvalidOperationException($"Machine '{restorableMachine.Name}' already has a step observer.");
    }

    RestorableMachine = restorableMachine;
    Journal = journal;
    MachineJournalOptions = machineJournalOptions ?? new MachineJournalOptions();
    restorableMachine.MachineStepObserver = ObservedStepBuffer;
  }

  public int NextStep { get; private set; }

  public int PendingStepCount => ObservedStepBuffer.Steps.Count;

  public async Task StartAsync(TContext context, CancellationToken cancellationToken = default)
  {
    if (MachineJournalRow.Read(Journal, RestorableMachine.Name, MachineJournalOptions.NestPath).Count > 0)
    {
      throw new InvalidOperationException($"Journal already has steps for machine '{RestorableMachine.Name}'. Call RestoreAsync instead of StartAsync.");
    }

    try
    {
      RestorableMachine.Start(context);
    }
    finally
    {
      await FlushAsync(cancellationToken).ConfigureAwait(false);
    }
  }

  public Task<bool> RestoreAsync(TContext context, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    IReadOnlyList<MachineJournalRow> rows = MachineJournalRow.Read(Journal, RestorableMachine.Name, MachineJournalOptions.NestPath);
    if (rows.Count == 0)
    {
      return Task.FromResult(false);
    }

    foreach (MachineJournalRow machineJournalRow in rows)
    {
      if (!string.Equals(machineJournalRow.MachineStepResult.DefinitionHash, RestorableMachine.DefinitionHash, StringComparison.Ordinal))
      {
        throw new MachineDefinitionChangedException(RestorableMachine.Name, machineJournalRow.MachineStepResult.DefinitionHash, RestorableMachine.DefinitionHash, machineJournalRow.Step);
      }
    }

    MachineJournalRow lastMachineJournalRow = rows[rows.Count - 1];
    MachineSnapshot machineSnapshot = new(lastMachineJournalRow.MachineStepResult.DefinitionHash, lastMachineJournalRow.MachineStepResult.ActiveMachineConfiguration)
    {
      Deferred = DeferredOf(lastMachineJournalRow),
    };
    RestorableMachine.Restore(machineSnapshot, context);
    NextStep = lastMachineJournalRow.Step + 1;
    return Task.FromResult(true);
  }

  public async Task<bool> StartOrRestoreAsync(TContext context, CancellationToken cancellationToken = default)
  {
    if (await RestoreAsync(context, cancellationToken).ConfigureAwait(false))
    {
      return true;
    }

    await StartAsync(context, cancellationToken).ConfigureAwait(false);
    return false;
  }

  public async Task SendAsync(ISignal signal, CancellationToken cancellationToken = default)
  {
    try
    {
      RestorableMachine.Send(signal);
    }
    finally
    {
      await FlushAsync(cancellationToken).ConfigureAwait(false);
    }
  }

  public async Task FlushAsync(CancellationToken cancellationToken = default)
  {
    while (ObservedStepBuffer.Steps.Count > 0)
    {
      cancellationToken.ThrowIfCancellationRequested();
      MachineStep machineStep = ObservedStepBuffer.Steps[0];
      MachineStepResult machineStepResult = new
      (
        RestorableMachine.DefinitionHash,
        SignalRecordOf(machineStep.Signal),
        machineStep.MachineConfiguration,
        machineStep.MachineStepOutcome,
        machineStep.Deferred.Count == 0 ? null : machineStep.Deferred.Select(signal => SignalRecordOf(signal)!).ToArray(),
        machineStep.Violations.Count == 0 ? null : machineStep.Violations.Select(static invariantViolated => new ViolationRecord(invariantViolated.State, invariantViolated.Invariant)).ToArray(),
        machineStep.Reason
      );
      IReadOnlyList<JournalEntry> existing = Journal.Entries;
      JournalEntry? previousJournalEntry = existing.Count == 0 ? null : existing[existing.Count - 1];
      JournalEntry journalEntry = new()
      {
        EventId = existing.Count + 1,
        Timestamp = MachineJournalOptions.TimeProvider.GetUtcNow(),
        NodeId = MachineJournalRow.NodeId(RestorableMachine.Name, NextStep),
        Kind = NodeKind.Compute,
        Result = machineStepResult,
        ResultHash = ProvenanceHash.Sha256Hex(machineStepResult, MachineJournalJsonContext.Default.MachineStepResult),
        NestPath = MachineJournalOptions.NestPath,
        PreviousEntryHash = previousJournalEntry is null ? null : ProvenanceHash.EntrySha256Hex(previousJournalEntry),
      };

      await Journal.AppendAsync(journalEntry, cancellationToken).ConfigureAwait(false);
      ObservedStepBuffer.Steps.RemoveAt(0);
      NextStep++;
    }
  }

  private ISignal[] DeferredOf(MachineJournalRow machineJournalRow)
  {
    IReadOnlyList<SignalRecord> records = machineJournalRow.MachineStepResult.Deferred ?? [];
    if (records.Count == 0)
    {
      return [];
    }

    if (MachineJournalOptions.SignalReader is not Func<SignalRecord, ISignal?> reader)
    {
      throw new InvalidOperationException
      (
        $"Journal for machine '{RestorableMachine.Name}' holds {records.Count.ToString(CultureInfo.InvariantCulture)} deferred signal(s) at step " +
        $"{machineJournalRow.Step.ToString(CultureInfo.InvariantCulture)}, but MachineJournalOptions.SignalReader is not set. Restore refuses rather than drop them."
      );
    }

    ISignal[] signals = new ISignal[records.Count];
    for (int i = 0; i < signals.Length; i++)
    {
      signals[i] = reader(records[i]) ?? throw new InvalidOperationException
      (
        $"Journal for machine '{RestorableMachine.Name}': SignalReader could not rebuild the deferred signal '{records[i].TypeName}' at step " +
        $"{machineJournalRow.Step.ToString(CultureInfo.InvariantCulture)}. Restore refuses rather than drop it."
      );
    }

    return signals;
  }

  private SignalRecord? SignalRecordOf(ISignal? signal)
  {
    if (signal is null)
    {
      return null;
    }

    Type type = signal.GetType();
    JsonElement? payload = null;
    if (MachineJournalOptions.SignalPayloadJsonSerializerOptions is JsonSerializerOptions jsonSerializerOptions && jsonSerializerOptions.TryGetTypeInfo(type, out JsonTypeInfo? jsonTypeInfo))
    {
      payload = JsonSerializer.SerializeToElement(signal, jsonTypeInfo);
    }

    return new SignalRecord(type.FullName ?? type.Name, payload);
  }

  private sealed class StepBuffer : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }
}
