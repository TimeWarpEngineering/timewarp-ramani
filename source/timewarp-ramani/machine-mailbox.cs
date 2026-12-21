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
// Send that throws does. The process function returns the step for a waited host signal.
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
//
// MachineMailbox:
// The event pump of a machine with a doActivity: thread-safe producers, one consumer at a time.
// Generated machines create and drive it; hosts use the machine's Send, SendAsync, WhenIdleAsync
// and Completion members.
//
// Completion:
// Gets a task that completes when the machine completes, faults when a step nobody awaits fails,
// and is cancelled when the host token is cancelled.
//
// IsConsumerThread:
// Gets a value indicating whether the calling thread is the consumer, running a step.
//
// QueuedCount:
// Gets the number of queued items (activity ends and host signals) not yet taken by the consumer.
//
// MaxConcurrentStepCount:
// Gets the most steps that ever ran at once. One unless the mailbox is broken; a test reads it.
//
// ObserveHostCancellation:
// Cancels Completion when hostCancellation is cancelled.
//
// Post:
// Posts a host signal. It runs in its own step after the items already queued.
//
// PostAndWaitAsync:
// Posts a host signal and returns a task that completes with the signal's MachineStep (the same
// instance reported to IMachineStepObserver.OnStep), or faults with the exception the step threw.
//
// PostActivityEnd:
// Posts the end of a doActivity (DoActivityCompleted or DoActivityFaulted). Activity ends run
// before queued host signals. Ignored after the pump stopped.
// The failure check and the enqueue are one critical section, so an end that races a failed
// step is dropped here instead of throwing into the activity's wrapper.
//
// RunExclusive:
// Runs action on the calling thread as the consumer (Start and Restore). Items posted meanwhile
// run after it, on the thread pool. An exception propagates to the caller.
//
// TrackUnwinding:
// Tells the mailbox about the task of a doActivity whose state was exited, so WhenIdleAsync waits
// for it to unwind.
//
// Complete:
// Completes Completion: the machine reached a final state of its top region.
//
// WhenIdleAsync:
// Waits until no item is queued, no step runs and every exited state's doActivity has unwound.
// An activity task never faults (the generated wrapper posts its exception), but stay safe.
//
// TryEnqueue:
// Queues the item and schedules a consumer when none runs; false (nothing queued) after the pump stopped.
//
// ReleaseConsumer:
// Hands the consumer role on (items arrived meanwhile) or goes idle and wakes WhenIdleAsync.
#endregion

namespace TimeWarp.Ramani;

public sealed class MachineMailbox
{
  private readonly object Gate = new();
  private readonly Queue<PumpItem> ActivityEnds = new();
  private readonly Queue<PumpItem> Signals = new();
  private readonly List<Task> Unwinding = [];
  private readonly string MachineName;
  private readonly Func<ISignal, bool, MachineStep?> Process;
  private readonly TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private TaskCompletionSource? IdleTaskCompletionSource;
  private bool IsDraining;
  private int ConsumerThreadId;
  private Exception? FailureException;
  private int MaxConcurrentSteps;
  private int RunningSteps;
  private CancellationTokenRegistration HostCancellationTokenRegistration;

  public MachineMailbox(string machineName, Func<ISignal, bool, MachineStep?> process)
  {
    ArgumentNullException.ThrowIfNull(machineName);
    ArgumentNullException.ThrowIfNull(process);
    MachineName = machineName;
    Process = process;
  }

  public Task Completion => TaskCompletionSource.Task;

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

  public int MaxConcurrentStepCount => Volatile.Read(ref MaxConcurrentSteps);

  public void ObserveHostCancellation(CancellationToken hostCancellationToken)
  {
    if (!hostCancellationToken.CanBeCanceled)
    {
      return;
    }

    HostCancellationTokenRegistration.Dispose();
    HostCancellationTokenRegistration = hostCancellationToken.Register
    (
      static (state, cancellationToken) => ((MachineMailbox)state!).TaskCompletionSource.TrySetCanceled(cancellationToken),
      this
    );
  }

  public void Post(ISignal signal)
  {
    ArgumentNullException.ThrowIfNull(signal);
    Enqueue(new PumpItem(signal, IsActivityEnd: false, DoneTaskCompletionSource: null));
  }

  public Task<MachineStep> PostAndWaitAsync(ISignal signal)
  {
    ArgumentNullException.ThrowIfNull(signal);
    TaskCompletionSource<MachineStep> doneTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Enqueue(new PumpItem(signal, IsActivityEnd: false, doneTaskCompletionSource));
    return doneTaskCompletionSource.Task;
  }

  public void PostActivityEnd(ISignal endSignal)
  {
    ArgumentNullException.ThrowIfNull(endSignal);
    _ = TryEnqueue(new PumpItem(endSignal, IsActivityEnd: true, DoneTaskCompletionSource: null));
  }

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

  public void Complete() => TaskCompletionSource.TrySetResult();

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
          IdleTaskCompletionSource ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
          idle = IdleTaskCompletionSource.Task;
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
        await Task.WhenAll(unwinding).ContinueWith(static _ => { }, TaskScheduler.Default).ConfigureAwait(false);
      }
    }
  }

  private void Enqueue(PumpItem pumpItem)
  {
    if (!TryEnqueue(pumpItem))
    {
      Exception? failureException;
      lock (Gate)
      {
        failureException = FailureException;
      }

      throw new InvalidOperationException($"Machine '{MachineName}' stopped after a step failed; see Completion.", failureException);
    }
  }

  private bool TryEnqueue(PumpItem pumpItem)
  {
    bool schedule = false;
    lock (Gate)
    {
      if (FailureException is not null)
      {
        return false;
      }

      (pumpItem.IsActivityEnd ? ActivityEnds : Signals).Enqueue(pumpItem);
      if (!IsDraining)
      {
        IsDraining = true;
        ConsumerThreadId = 0;
        schedule = true;
      }
    }

    if (schedule)
    {
      ThreadPool.UnsafeQueueUserWorkItem(static machineMailbox => machineMailbox.Drain(), this, preferLocal: false);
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
      PumpItem pumpItem;
      lock (Gate)
      {
        if (FailureException is not null || !TryDequeue(out pumpItem))
        {
          break;
        }
      }

      try
      {
        MachineStep? machineStep = RunStep(() => Process(pumpItem.Signal, pumpItem.IsActivityEnd));
        if (pumpItem.DoneTaskCompletionSource is not null)
        {
          if (machineStep is null)
          {
            pumpItem.DoneTaskCompletionSource.TrySetException(new InvalidOperationException($"Machine '{MachineName}' finished a waited signal without a step."));
          }
          else
          {
            pumpItem.DoneTaskCompletionSource.TrySetResult(machineStep);
          }
        }
      }
      catch (Exception exception) when (pumpItem.DoneTaskCompletionSource is not null)
      {
        pumpItem.DoneTaskCompletionSource.TrySetException(exception);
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

  private void ReleaseConsumer()
  {
    bool schedule = false;
    TaskCompletionSource? idleTaskCompletionSource = null;
    lock (Gate)
    {
      ConsumerThreadId = 0;
      if (FailureException is null && (ActivityEnds.Count > 0 || Signals.Count > 0))
      {
        schedule = true;
      }
      else
      {
        IsDraining = false;
        idleTaskCompletionSource = IdleTaskCompletionSource;
        IdleTaskCompletionSource = null;
      }
    }

    if (schedule)
    {
      ThreadPool.UnsafeQueueUserWorkItem(static machineMailbox => machineMailbox.Drain(), this, preferLocal: false);
    }

    idleTaskCompletionSource?.TrySetResult();
  }

  private bool TryDequeue(out PumpItem pumpItem)
  {
    if (ActivityEnds.Count > 0)
    {
      pumpItem = ActivityEnds.Dequeue();
      return true;
    }

    if (Signals.Count > 0)
    {
      pumpItem = Signals.Dequeue();
      return true;
    }

    pumpItem = default;
    return false;
  }

  private void Fail(Exception exception)
  {
    List<TaskCompletionSource<MachineStep>> waiting = [];
    lock (Gate)
    {
      FailureException ??= exception;
      foreach (PumpItem queuedPumpItem in ActivityEnds.Concat(Signals))
      {
        if (queuedPumpItem.DoneTaskCompletionSource is not null)
        {
          waiting.Add(queuedPumpItem.DoneTaskCompletionSource);
        }
      }

      ActivityEnds.Clear();
      Signals.Clear();
    }

    InvalidOperationException stoppedInvalidOperationException = new($"Machine '{MachineName}' stopped after a step failed; see Completion.", exception);
    foreach (TaskCompletionSource<MachineStep> doneTaskCompletionSource in waiting)
    {
      doneTaskCompletionSource.TrySetException(stoppedInvalidOperationException);
    }

    TaskCompletionSource.TrySetException(exception);
  }

  private readonly record struct PumpItem(ISignal Signal, bool IsActivityEnd, TaskCompletionSource<MachineStep>? DoneTaskCompletionSource);
}
