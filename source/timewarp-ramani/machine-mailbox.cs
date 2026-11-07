#region Purpose
// The single-threaded event pump of a machine with a doActivity: a thread-safe mailbox with one
// logical consumer, so run-to-completion holds when signals and activity ends arrive from other threads.
#endregion
#region Design
// 060-008. UML 2.5.1 14.2.3.9.1: an event occurrence is dispatched only when the previous one has been
// fully processed (run-to-completion). A doActivity runs concurrently with its state (14.2.3.4.3), so
// its end arrives on another thread; handling it there would run guards and actions beside a signal
// handled on the host's thread, racing on the context and the current state, and the activation-id
// check for a stale end would race too (example.md, "Event pump requirement").
//
// Shape (decision): an actor mailbox. Producers only enqueue: Post (host signals), PostAndWaitAsync
// (a host signal whose MachineStep the caller awaits; the same instance the observer receives) and
// PostActivityEnd (doActivity ends, from the activity's own thread). At most one consumer drains at a
// time, one item per run-to-completion step.
// The consumer is a thread-pool work item scheduled by the producer that finds the mailbox idle; it
// never runs on the producer's thread, so a Do end is never handled on the Do's thread and a host
// signal never runs a step inside Post. RunExclusive makes the calling thread the consumer for Start
// and Restore, which must enter states (and start activities) before anything is drained.
// Rejected: a dedicated consumer thread per machine (one blocked thread per idle machine, and a stop
// protocol for it); "drain on the posting thread when idle" (a Do end would run its transition on the
// Do's thread, and a host that posts would pay for other producers' steps); a lock around every step
// (callers on several threads would interleave their steps in lock order, and a behavior that sends
// a signal would re-enter the lock).
//
// Lanes: activity ends are drained before host signals. When a doActivity completes, the state's
// completion event is generated, and completion events are dispatched before any other pending event
// (14.2.3.8.3). Faults use the same lane so the Do's outcome, whichever it is, is handled first.
// Within a lane the order is first in, first out, so each producer's items keep their order.
// Signals sent by a behavior during a step do not come here: the generated Send puts them in the
// machine's own run-to-completion pool (EventPool), which is drained before the next mailbox item.
//
// Failures (decision). A step that throws reaches whoever can observe it: RunExclusive rethrows to its
// caller, and PostAndWaitAsync faults the caller's task; the machine keeps running, as a synchronous
// Send that throws does (060-007). The process function returns the step for a waited host signal.
// For an activity end the return is unused and may be null (a dropped end, or no observer attached).
// A step nobody awaits (a Post, an activity end) fails the machine:
// the pump stops, Completion faults with the exception, items still queued are dropped (their waiters
// fault), and every later Post throws. Rejected: dropping the exception, and continuing after it (the
// model has a gap, MachineDoActivityFaultedException, or a behavior failed: later steps would run on
// a configuration nobody checked).
//
// Completion completes when the generated machine calls Complete (a final state of the top region is
// active), faults as above, and is cancelled when the host token passed to ObserveHostCancellation is
// cancelled. A host shutdown is not a fault: activities linked to the token end without posting
// anything (example.md, "Cancel from outside the machine is a distinct event").
//
// WhenIdleAsync waits until both lanes are empty, no step runs, and every activity of an exited state
// has finished unwinding (TrackUnwinding), so a test or a host shutdown can observe a quiet machine.
// An activity of an active state is not waited for: it may run for as long as its state is active.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// The event pump of a machine with a doActivity: thread-safe producers, one consumer at a time.
/// Generated machines create and drive it; hosts use the machine's Send, SendAsync, WhenIdleAsync
/// and Completion members.
/// </summary>
public sealed class MachineMailbox
{
  private readonly object Gate = new();
  private readonly Queue<PumpItem> ActivityEnds = new();
  private readonly Queue<PumpItem> Signals = new();
  private readonly List<Task> Unwinding = [];
  private readonly string MachineName;
  private readonly Func<ISignal, bool, MachineStep?> Process;
  private readonly TaskCompletionSource CompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private TaskCompletionSource? IdleSource;
  private bool IsDraining;
  private int ConsumerThreadId;
  private Exception? Failure;
  private int MaxConcurrentSteps;
  private int RunningSteps;
  private CancellationTokenRegistration HostRegistration;

  /// <summary>
  /// Creates the mailbox.
  /// </summary>
  /// <param name="machineName">The machine name, for messages.</param>
  /// <param name="process">Runs one step: the item and whether it is an activity end. Returns the step for a host signal. For an activity end the value is unused and may be null. Called by one consumer at a time.</param>
  public MachineMailbox(string machineName, Func<ISignal, bool, MachineStep?> process)
  {
    ArgumentNullException.ThrowIfNull(machineName);
    ArgumentNullException.ThrowIfNull(process);
    MachineName = machineName;
    Process = process;
  }

  /// <summary>
  /// Gets a task that completes when the machine completes, faults when a step nobody awaits fails,
  /// and is cancelled when the host token is cancelled.
  /// </summary>
  public Task Completion => CompletionSource.Task;

  /// <summary>
  /// Gets a value indicating whether the calling thread is the consumer, running a step.
  /// </summary>
  public bool IsConsumerThread
  {
    get
    {
      lock (Gate)
      {
        return IsDraining && ConsumerThreadId == Environment.CurrentManagedThreadId;
      }
    }
  }

  /// <summary>
  /// Gets the number of queued items (activity ends and host signals) not yet taken by the consumer.
  /// </summary>
  public int QueuedCount
  {
    get
    {
      lock (Gate)
      {
        return ActivityEnds.Count + Signals.Count;
      }
    }
  }

  /// <summary>
  /// Gets the most steps that ever ran at once. One unless the mailbox is broken; a test reads it.
  /// </summary>
  public int MaxConcurrentStepCount => Volatile.Read(ref MaxConcurrentSteps);

  /// <summary>
  /// Cancels <see cref="Completion"/> when <paramref name="hostCancellation"/> is cancelled.
  /// </summary>
  /// <param name="hostCancellation">The host's token.</param>
  public void ObserveHostCancellation(CancellationToken hostCancellation)
  {
    if (!hostCancellation.CanBeCanceled)
    {
      return;
    }

    HostRegistration.Dispose();
    HostRegistration = hostCancellation.Register
    (
      static (state, token) => ((MachineMailbox)state!).CompletionSource.TrySetCanceled(token),
      this
    );
  }

  /// <summary>
  /// Posts a host signal. It runs in its own step after the items already queued.
  /// </summary>
  /// <param name="signal">The signal.</param>
  /// <exception cref="InvalidOperationException">The pump stopped after a failed step.</exception>
  public void Post(ISignal signal)
  {
    ArgumentNullException.ThrowIfNull(signal);
    Enqueue(new PumpItem(signal, IsActivityEnd: false, Done: null));
  }

  /// <summary>
  /// Posts a host signal and returns a task that completes with the signal's <see cref="MachineStep"/>
  /// (the same instance reported to <see cref="IMachineStepObserver.OnStep"/>), or faults with the
  /// exception the step threw.
  /// </summary>
  /// <param name="signal">The signal.</param>
  /// <returns>A task that completes with the signal's step.</returns>
  /// <exception cref="InvalidOperationException">The pump stopped after a failed step.</exception>
  public Task<MachineStep> PostAndWaitAsync(ISignal signal)
  {
    ArgumentNullException.ThrowIfNull(signal);
    TaskCompletionSource<MachineStep> done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Enqueue(new PumpItem(signal, IsActivityEnd: false, done));
    return done.Task;
  }

  /// <summary>
  /// Posts the end of a doActivity (<see cref="DoActivityCompleted"/> or <see cref="DoActivityFaulted"/>).
  /// Activity ends run before queued host signals. Ignored after the pump stopped.
  /// </summary>
  /// <param name="end">The activity end.</param>
  public void PostActivityEnd(ISignal end)
  {
    ArgumentNullException.ThrowIfNull(end);
    // The failure check and the enqueue are one critical section, so an end that races a failed
    // step is dropped here instead of throwing into the activity's wrapper.
    _ = TryEnqueue(new PumpItem(end, IsActivityEnd: true, Done: null));
  }

  /// <summary>
  /// Runs <paramref name="action"/> on the calling thread as the consumer (Start and Restore). Items
  /// posted meanwhile run after it, on the thread pool. An exception propagates to the caller.
  /// </summary>
  /// <param name="action">The work to run as the consumer.</param>
  /// <exception cref="InvalidOperationException">Another step is running.</exception>
  public void RunExclusive(Action action)
  {
    ArgumentNullException.ThrowIfNull(action);
    lock (Gate)
    {
      if (IsDraining)
      {
        throw new InvalidOperationException($"Machine '{MachineName}' is running a step on another thread.");
      }

      IsDraining = true;
      ConsumerThreadId = Environment.CurrentManagedThreadId;
    }

    try
    {
      RunStep(action);
    }
    finally
    {
      ReleaseConsumer();
    }
  }

  /// <summary>
  /// Tells the mailbox about the task of a doActivity whose state was exited, so WhenIdleAsync waits
  /// for it to unwind.
  /// </summary>
  /// <param name="activity">The activity's task.</param>
  public void TrackUnwinding(Task activity)
  {
    ArgumentNullException.ThrowIfNull(activity);
    lock (Gate)
    {
      Unwinding.RemoveAll(static task => task.IsCompleted);
      if (!activity.IsCompleted)
      {
        Unwinding.Add(activity);
      }
    }
  }

  /// <summary>
  /// Completes <see cref="Completion"/>: the machine reached a final state of its top region.
  /// </summary>
  public void Complete() => CompletionSource.TrySetResult();

  /// <summary>
  /// Waits until no item is queued, no step runs and every exited state's doActivity has unwound.
  /// </summary>
  /// <returns>A task that completes when the pump is idle.</returns>
  public async Task WhenIdleAsync()
  {
    while (true)
    {
      Task[] unwinding;
      Task? idle = null;
      lock (Gate)
      {
        Unwinding.RemoveAll(static task => task.IsCompleted);
        unwinding = Unwinding.ToArray();
        if (IsDraining || ActivityEnds.Count > 0 || Signals.Count > 0)
        {
          IdleSource ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
          idle = IdleSource.Task;
        }
        else if (unwinding.Length == 0)
        {
          return;
        }
      }

      if (idle is not null)
      {
        await idle.ConfigureAwait(false);
      }
      else
      {
        // An activity task never faults (the generated wrapper posts its exception), but stay safe.
        await Task.WhenAll(unwinding).ContinueWith(static _ => { }, TaskScheduler.Default).ConfigureAwait(false);
      }
    }
  }

  private void Enqueue(PumpItem item)
  {
    if (!TryEnqueue(item))
    {
      Exception? failure;
      lock (Gate)
      {
        failure = Failure;
      }

      throw new InvalidOperationException($"Machine '{MachineName}' stopped after a step failed; see Completion.", failure);
    }
  }

  // Queues the item and schedules a consumer when none runs; false (nothing queued) after the pump stopped.
  private bool TryEnqueue(PumpItem item)
  {
    bool schedule = false;
    lock (Gate)
    {
      if (Failure is not null)
      {
        return false;
      }

      (item.IsActivityEnd ? ActivityEnds : Signals).Enqueue(item);
      if (!IsDraining)
      {
        IsDraining = true;
        ConsumerThreadId = 0;
        schedule = true;
      }
    }

    if (schedule)
    {
      ThreadPool.UnsafeQueueUserWorkItem(static mailbox => mailbox.Drain(), this, preferLocal: false);
    }

    return true;
  }

  private void Drain()
  {
    lock (Gate)
    {
      ConsumerThreadId = Environment.CurrentManagedThreadId;
    }

    while (true)
    {
      PumpItem item;
      lock (Gate)
      {
        if (Failure is not null || !TryDequeue(out item))
        {
          break;
        }
      }

      try
      {
        MachineStep? step = RunStep(() => Process(item.Signal, item.IsActivityEnd));
        if (item.Done is not null)
        {
          if (step is null)
          {
            item.Done.TrySetException(new InvalidOperationException($"Machine '{MachineName}' finished a waited signal without a step."));
          }
          else
          {
            item.Done.TrySetResult(step);
          }
        }
      }
      catch (Exception exception) when (item.Done is not null)
      {
        item.Done.TrySetException(exception);
      }
      catch (Exception exception)
      {
        Fail(exception);
      }
    }

    ReleaseConsumer();
  }

  private void EnterRunningStep()
  {
    int running = Interlocked.Increment(ref RunningSteps);
    int max = Volatile.Read(ref MaxConcurrentSteps);
    while (running > max)
    {
      int seen = Interlocked.CompareExchange(ref MaxConcurrentSteps, running, max);
      if (seen == max)
      {
        break;
      }

      max = seen;
    }
  }

  private void RunStep(Action step)
  {
    EnterRunningStep();
    try
    {
      step();
    }
    finally
    {
      Interlocked.Decrement(ref RunningSteps);
    }
  }

  private T RunStep<T>(Func<T> step)
  {
    EnterRunningStep();
    try
    {
      return step();
    }
    finally
    {
      Interlocked.Decrement(ref RunningSteps);
    }
  }

  // Hands the consumer role on (items arrived meanwhile) or goes idle and wakes WhenIdleAsync.
  private void ReleaseConsumer()
  {
    bool schedule = false;
    TaskCompletionSource? idle = null;
    lock (Gate)
    {
      ConsumerThreadId = 0;
      if (Failure is null && (ActivityEnds.Count > 0 || Signals.Count > 0))
      {
        schedule = true;
      }
      else
      {
        IsDraining = false;
        idle = IdleSource;
        IdleSource = null;
      }
    }

    if (schedule)
    {
      ThreadPool.UnsafeQueueUserWorkItem(static mailbox => mailbox.Drain(), this, preferLocal: false);
    }

    idle?.TrySetResult();
  }

  private bool TryDequeue(out PumpItem item)
  {
    if (ActivityEnds.Count > 0)
    {
      item = ActivityEnds.Dequeue();
      return true;
    }

    if (Signals.Count > 0)
    {
      item = Signals.Dequeue();
      return true;
    }

    item = default;
    return false;
  }

  private void Fail(Exception exception)
  {
    List<TaskCompletionSource<MachineStep>> waiting = [];
    lock (Gate)
    {
      Failure ??= exception;
      foreach (PumpItem queued in ActivityEnds.Concat(Signals))
      {
        if (queued.Done is not null)
        {
          waiting.Add(queued.Done);
        }
      }

      ActivityEnds.Clear();
      Signals.Clear();
    }

    InvalidOperationException stopped = new($"Machine '{MachineName}' stopped after a step failed; see Completion.", exception);
    foreach (TaskCompletionSource<MachineStep> done in waiting)
    {
      done.TrySetException(stopped);
    }

    CompletionSource.TrySetException(exception);
  }

  private readonly record struct PumpItem(ISignal Signal, bool IsActivityEnd, TaskCompletionSource<MachineStep>? Done);
}
