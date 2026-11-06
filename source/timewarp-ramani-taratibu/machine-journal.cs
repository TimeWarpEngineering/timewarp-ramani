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
// Deferred queue (060-007): each row stores the deferred queue after its step, in full, as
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
#endregion

namespace TimeWarp.Ramani.Taratibu;

/// <summary>
/// Journals the steps of one machine instance through an <see cref="IJournal"/> and restores it.
/// </summary>
/// <typeparam name="TContext">The machine's context type.</typeparam>
public sealed class MachineJournal<TContext>
{
  private readonly IRestorableMachine<TContext> Machine;
  private readonly IJournal Journal;
  private readonly MachineJournalOptions Options;
  private readonly StepBuffer Buffer = new();

  /// <summary>
  /// Attaches a journal to <paramref name="machine"/>. The machine's step observer is set to this journal.
  /// </summary>
  /// <param name="machine">The machine. It must not be started and must have no step observer.</param>
  /// <param name="journal">The journal rows are appended to.</param>
  /// <param name="options">Nest path, clock and signal payload contract; defaults when null.</param>
  /// <exception cref="InvalidOperationException">The machine is started or already has a step observer.</exception>
  public MachineJournal(IRestorableMachine<TContext> machine, IJournal journal, MachineJournalOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(machine);
    ArgumentNullException.ThrowIfNull(journal);
    if (machine.IsStarted)
    {
      throw new InvalidOperationException($"Machine '{machine.Name}' is already started. Attach the journal before Start or Restore.");
    }

    if (machine.StepObserver is not null)
    {
      throw new InvalidOperationException($"Machine '{machine.Name}' already has a step observer.");
    }

    Machine = machine;
    Journal = journal;
    Options = options ?? new MachineJournalOptions();
    machine.StepObserver = Buffer;
  }

  /// <summary>
  /// Gets the step number the next appended row will have.
  /// </summary>
  public int NextStep { get; private set; }

  /// <summary>
  /// Gets the number of completed steps that have no row yet (a failed append, or a direct Send).
  /// </summary>
  public int PendingStepCount => Buffer.Steps.Count;

  /// <summary>
  /// Starts the machine and appends the Started row (step 0) and any steps run during Start.
  /// </summary>
  /// <param name="context">The context object passed to every behavior.</param>
  /// <param name="cancellationToken">Token used to cancel the append.</param>
  /// <returns>A task that completes when the rows are appended.</returns>
  /// <exception cref="InvalidOperationException">The journal already has rows for this machine; restore it instead.</exception>
  public async Task StartAsync(TContext context, CancellationToken cancellationToken = default)
  {
    if (MachineJournalRow.Read(Journal, Machine.Name, Options.NestPath).Count > 0)
    {
      throw new InvalidOperationException($"Journal already has steps for machine '{Machine.Name}'. Call RestoreAsync instead of StartAsync.");
    }

    try
    {
      Machine.Start(context);
    }
    finally
    {
      await FlushAsync(cancellationToken).ConfigureAwait(false);
    }
  }

  /// <summary>
  /// Restores the machine from the last journaled step without running any behavior.
  /// </summary>
  /// <param name="context">The context object passed to every behavior.</param>
  /// <param name="cancellationToken">Token used to cancel the operation.</param>
  /// <returns>True when the machine was restored; false when the journal has no rows for it (start it instead).</returns>
  /// <exception cref="MachineDefinitionChangedException">A row was written under another definition.</exception>
  /// <exception cref="MachineConfigurationNotValidException">The last row's configuration is not valid for this definition.</exception>
  /// <exception cref="InvalidOperationException">The rows are not a gap-free sequence of machine steps.</exception>
  public Task<bool> RestoreAsync(TContext context, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    IReadOnlyList<MachineJournalRow> rows = MachineJournalRow.Read(Journal, Machine.Name, Options.NestPath);
    if (rows.Count == 0)
    {
      return Task.FromResult(false);
    }

    foreach (MachineJournalRow row in rows)
    {
      if (!string.Equals(row.Result.DefinitionHash, Machine.DefinitionHash, StringComparison.Ordinal))
      {
        throw new MachineDefinitionChangedException(Machine.Name, row.Result.DefinitionHash, Machine.DefinitionHash, row.Step);
      }
    }

    MachineJournalRow last = rows[rows.Count - 1];
    MachineSnapshot snapshot = new(last.Result.DefinitionHash, last.Result.ActiveConfiguration)
    {
      Deferred = DeferredOf(last),
    };
    Machine.Restore(snapshot, context);
    NextStep = last.Step + 1;
    return Task.FromResult(true);
  }

  /// <summary>
  /// Restores the machine when the journal has rows for it; otherwise starts it.
  /// </summary>
  /// <param name="context">The context object passed to every behavior.</param>
  /// <param name="cancellationToken">Token used to cancel the operation.</param>
  /// <returns>True when restored; false when started.</returns>
  public async Task<bool> StartOrRestoreAsync(TContext context, CancellationToken cancellationToken = default)
  {
    if (await RestoreAsync(context, cancellationToken).ConfigureAwait(false))
    {
      return true;
    }

    await StartAsync(context, cancellationToken).ConfigureAwait(false);
    return false;
  }

  /// <summary>
  /// Sends a signal and appends a row for every step it completed, including signals sent by behaviors.
  /// </summary>
  /// <param name="signal">The signal.</param>
  /// <param name="cancellationToken">Token used to cancel the append.</param>
  /// <returns>A task that completes when the rows are appended.</returns>
  public async Task SendAsync(ISignal signal, CancellationToken cancellationToken = default)
  {
    try
    {
      Machine.Send(signal);
    }
    finally
    {
      await FlushAsync(cancellationToken).ConfigureAwait(false);
    }
  }

  /// <summary>
  /// Appends every completed step that has no row yet: a step whose append failed or was cancelled, or
  /// a signal sent with the machine's Send directly. Steps keep their numbers and are written in order.
  /// </summary>
  /// <param name="cancellationToken">Token used to cancel the append.</param>
  /// <returns>A task that completes when every pending step is appended.</returns>
  public async Task FlushAsync(CancellationToken cancellationToken = default)
  {
    while (Buffer.Steps.Count > 0)
    {
      cancellationToken.ThrowIfCancellationRequested();
      MachineStep step = Buffer.Steps[0];
      MachineStepResult result = new
      (
        Machine.DefinitionHash,
        SignalRecordOf(step.Signal),
        step.Configuration,
        step.Outcome,
        step.Deferred.Count == 0 ? null : step.Deferred.Select(signal => SignalRecordOf(signal)!).ToArray(),
        step.Violations.Count == 0 ? null : step.Violations.Select(static violation => new ViolationRecord(violation.State, violation.Invariant)).ToArray(),
        step.Reason
      );
      IReadOnlyList<JournalEntry> existing = Journal.Entries;
      JournalEntry? previous = existing.Count == 0 ? null : existing[existing.Count - 1];
      JournalEntry entry = new()
      {
        EventId = existing.Count + 1,
        Timestamp = Options.TimeProvider.GetUtcNow(),
        NodeId = MachineJournalRow.NodeId(Machine.Name, NextStep),
        Kind = NodeKind.Compute,
        Result = result,
        ResultHash = ProvenanceHash.Sha256Hex(result, MachineJournalJsonContext.Default.MachineStepResult),
        NestPath = Options.NestPath,
        PreviousEntryHash = previous is null ? null : ProvenanceHash.EntrySha256Hex(previous),
      };

      // Remove the step only after the append returns: a failed append keeps it for the next flush.
      await Journal.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
      Buffer.Steps.RemoveAt(0);
      NextStep++;
    }
  }

  private ISignal[] DeferredOf(MachineJournalRow row)
  {
    IReadOnlyList<SignalRecord> records = row.Result.Deferred ?? [];
    if (records.Count == 0)
    {
      return [];
    }

    if (Options.SignalReader is not Func<SignalRecord, ISignal?> reader)
    {
      throw new InvalidOperationException
      (
        $"Journal for machine '{Machine.Name}' holds {records.Count.ToString(CultureInfo.InvariantCulture)} deferred signal(s) at step " +
        $"{row.Step.ToString(CultureInfo.InvariantCulture)}, but MachineJournalOptions.SignalReader is not set. Restore refuses rather than drop them."
      );
    }

    ISignal[] signals = new ISignal[records.Count];
    for (int i = 0; i < signals.Length; i++)
    {
      signals[i] = reader(records[i]) ?? throw new InvalidOperationException
      (
        $"Journal for machine '{Machine.Name}': SignalReader could not rebuild the deferred signal '{records[i].TypeName}' at step " +
        $"{row.Step.ToString(CultureInfo.InvariantCulture)}. Restore refuses rather than drop it."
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
    if (Options.SignalPayloadOptions is JsonSerializerOptions options && options.TryGetTypeInfo(type, out JsonTypeInfo? typeInfo))
    {
      payload = JsonSerializer.SerializeToElement(signal, typeInfo);
    }

    return new SignalRecord(type.FullName ?? type.Name, payload);
  }

  private sealed class StepBuffer : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep step) => Steps.Add(step);
  }
}
