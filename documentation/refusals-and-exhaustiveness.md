# Refusals and exhaustiveness

This page covers how a Ramani machine answers a signal it has no transition for, how a state refuses
a signal with a reason, and how `.Exhaustive()` proves at compile time that every (state, signal) pair
has an answer.

## The default: an unmatched signal is ignored

UML 2.5.1 14.2.3.9.1 says that a signal with no enabled transition, which no active state defers, is
discarded. Ramani keeps that rule. It does not throw by default.

A discarded signal is now visible to the caller:

- The step reports `MachineStepOutcome.Ignored`. Before task 008 this value was named `Discarded`.
  The journal still writes it as `"Discarded"`, so rows written before the rename still read back.
- The `OnUnhandled` partial hook runs, as before. A host can still implement it to log the signal or
  throw.
- The generated machine raises `SignalIgnored` with an `IgnoredSignal<TContext>`: the signal, the
  active configuration and the context.

In a composite state, the signal goes to the innermost active state first, then to each state that
contains it (14.2.3.9.4). It is ignored only after the whole chain has no transition, deferral or
refusal for it. A machine reports one `Ignored` step and raises one event per signal, never one per
level.

## Refusing a signal

A refusal is a decision the author writes down: "this signal is not legal here, and here is why".
It is reported apart from `Ignored` in every place a result shows up:

| Where | Ignored | Refused |
|-------|---------|---------|
| `MachineStep.MachineStepOutcome` | `Ignored` | `Refused` |
| `MachineStep.Reason` | null | the reason |
| Event | `SignalIgnored` | `SignalRefused` (`RefusedSignal<TContext>.Reason`) |
| `OnUnhandled` | runs | does not run |
| Journal row | `"outcome":"Discarded"` | `"outcome":"Refused"`, `"reason":"..."` |

A refusal fires no transition and runs no behavior.

## The caller reads the step

`Send` and `SendAsync` hand back the step for the signal that was passed. It is the same instance
`IMachineStepObserver.OnStep` receives, so a host reads accepted, ignored, deferred or refused without
putting a `TaskCompletionSource` on the signal. A refusal is `MachineStepOutcome = Refused`, and
`MachineStep.Reason` is the reason from `.Refuse<T>` or `.RefuseOthers`. The observer and
`SignalRefused` still run.

```csharp
MachineStep? step = machine.Send(new CloseDoor());
if (step is { MachineStepOutcome: MachineStepOutcome.Refused })
{
  log.Write(step.Reason);
}
```

A machine with no do-activity returns that step from `Send` when this call ran it. Orthogonal machines
and submachine hosts use the same `Send`. A send from inside a behavior sees the step already running,
so the signal is queued until this step finishes and `Send` returns null. The queued step is reported
to the observer before the outer `Send` returns. There is no `Queued` outcome: `Deferred` already means
the signal was deferred.

On a machine with no do-activity, `Send` returns `MachineStep?`. A `machine.Send` method group does
not convert to `Action<ISignal>` (CS0407). Write `signal => machine.Send(signal)`. A machine with a
do-activity keeps `void Send`, and that method group still converts.

A machine with a do-activity keeps `Send` as `void` (it posts and returns before the step runs).
`SendAsync` returns `Task<MachineStep>`. From the pump's consumer thread (a behavior, or `Start`),
`SendAsync` queues the signal and the task completes with the step after the current one. Awaiting
that task from the behavior that is still running the step deadlocks: the pool cannot reach the queued
signal until the behavior returns. Read the task after the behavior returns. By then it is already
complete, because the pool drains the queued signal before the outer step's call returns.

```csharp
.On<Ask>().Internal().Effect(static (ctx, _) =>
{
  ctx.Answer = ctx.Machine.SendAsync(new Ping());
}).Done()
// after SendAsync(new Ask()) has returned:
MachineStep ping = await ctx.Answer;
```

A failed step produces no step record. The machine restores its configuration and history.
Changes to the context and external systems remain. A failed initial step leaves the machine
unstarted, so you can retry `Start`. If a released signal fails, the original exception identifies
it in `Data["ReleasedSignal"]`.

Only signals queued by the failed step are dropped, and their tasks fault. Synchronous `Send`
throws and earlier signals run on the next drain. On a do-activity machine, an awaited drain
runs retained signals before reporting the first failure to the `SendAsync` caller. If a posted
signal or activity end fails without a waiting caller, the pump stops. `Completion` and all
outstanding waiters fault.

`IRestorableMachine<T>.Send` stays `void`. A journal calls that and reads the step from the observer.
The public `Send` (no do-activity) or `SendAsync` (do-activity) is what a caller awaits.

In a submachine, the containing machine's `Send` returns the step. A refusal inside the submachine is
that step, `Refused`, with the submachine's reason. See Submachines below.

The pool entry is a struct beside the step the pump already builds. A `TaskCompletionSource` is
allocated only for a `SendAsync` made from a behavior. Nothing uses reflection.

### `.Refuse<TSignal>(reason)`

```csharp
.State(Door.Closed)
  .On<OpenDoor>().GoTo(Door.Opened).Done()
  .Refuse<CloseDoor>("the door is already closed")
  .Done()
```

- The constant overload takes a compile-time constant string.
- It is a row of its state, so it has the same priority as that state's transitions. In each state of
  the active chain, innermost first, Ramani tries the state's transitions, then its explicit refusals,
  then its deferral. So a substate's refusal shadows a container's transition on the same signal.
- A guarded transition next to a refusal of the same type falls back to the refusal when every guard
  is false.
- A signal of a subtype is refused too. When two refused types both match, the most specific one wins.
- A state lists each type once, and cannot both defer and refuse one type. Build throws, and the
  generator reports SM023.

### `.Refuse<TSignal>(reasonFactory)`

```csharp
.State(Door.Closed)
  .On<OpenDoor>().GoTo(Door.Opened).Done()
  .Refuse<CloseDoor>(static context => $"door {context.Id} is already closed")
  .Done()
```

The factory overload is the same row as the constant one. The reason is built from the context when the
signal is refused, so a host can name a task id or the legal next command without faking the refusal as
an internal transition. The factory is a static method, or a lambda that captures nothing, and takes the
context only. It does not take the signal: a reason that needs the signal uses `.RefuseOthers`.

Dispatch, events, the journal and diagrams treat it as an explicit `.Refuse<T>()`:

- The step is `Refused`, and `MachineStep.Reason` is the factory's text. `SignalRefused` carries that
  text. The journal writes `"outcome":"Refused"` and `"reason"` from the step. `OnUnhandled` does not run.
- It has the same priority as a constant refusal: after the state's transitions, before its deferral,
  innermost first. A substate's dynamic refusal shadows a container's transition. A guarded transition
  falls back to it when every guard is false. The most specific refused type wins.
- `SignalsRefusedIn(state)` lists the type, in declaration order, beside any constant refusals.
- `.Exhaustive()` treats it as deciding `(state, T)` and its subtypes. It is an explicit decision, so
  the generator does not report SM029 for it.
- Mermaid and Pele draw `CloseDoor / refuse`, the same line as the constant form.
- A duplicate type, or a type the state also defers, throws in `Build` and the generator reports SM023.
  A refusal behind an unguarded transition or an `.Else()` on that type or a supertype reports SM030.
- The definition hash covers the factory, the same way it covers `RefuseOthers`. A machine that declares
  no dynamic refusal keeps the hash it had.

### `.RefuseOthers(reasonFactory)`

```csharp
.State(Door.Locked)
  .On<UnlockDoor>().GoTo(Door.Closed).Done()
  .RefuseOthers(static (context, signal) => "the door is locked")
  .Done()
```

`RefuseOthers` works like the `default:` arm of a C# `switch`. It refuses every signal that nothing
else in the active configuration decides. Ramani asks it only after the whole chain (the state and
every container) has no transition, explicit refusal or deferral for the signal. A `RefuseOthers` on
a substate therefore never swallows a signal that its container handles. If several states in the
chain declare one, the innermost one answers. The factory is a static method, or a lambda that captures
nothing, that takes the context and the signal.

A `RefuseOthers` also catches signals outside the machine's signal universe.

**Trade-off:** `RefuseOthers` satisfies `.Exhaustive()` for its state, and for every state inside it,
with one generic reason. A pair the author forgot is then refused rather than reported. That trade is
accepted, as with a `switch` default arm. In an exhaustive machine the generator notes each
`RefuseOthers` with SM029.

### Machine-wide `.RefuseOthers(reasonFactory)`

```csharp
Machine.Named<TaskPhase, TaskLog>("task")
  .RefuseOthers(static (context, state, signal) => $"{signal.GetType().Name} is not legal in {state}")
  .Initial(TaskPhase.Backlog)
  ...
```

A host whose rule is "anything not handled here is refused, never silently ignored" declares that rule
once, on the machine builder, instead of a `RefuseOthers` on every top-level state or an artificial root
composite around every state. It is the same as a `RefuseOthers` on UML's implicit top state, whose
region contains every state.

- **Order.** Ramani asks it last: after the whole active chain has no transition, explicit refusal or
  deferral for the signal, and after every state-level `RefuseOthers`. A state-level `RefuseOthers`
  therefore still takes precedence (the innermost declarer answers).
- **Result.** The same as a state-level refusal: `MachineStepOutcome = Refused` with the reason, `SignalRefused`,
  and a `"Refused"` journal row. `OnUnhandled` never runs, and no signal is ever `Ignored`.
- **Factory.** `Func<TContext, TState, ISignal, string>`: the context, the innermost active state and
  the signal, so the reason can name the state. In an orthogonal machine the state is the first active
  leaf in configuration order (the leaf of the first region); the full configuration is on the
  `SignalRefused` payload. Like every factory it is a static method or a lambda that captures nothing.
- **Signals outside the universe** are refused too, as a state-level `RefuseOthers` refuses them.
- **One per machine.** A second call throws, and the generator reports SM023.
- **Dead `OnUnhandled`.** A machine that declares it and also implements `OnUnhandled` has a hook that
  can never run. The generator reports SM031 (Warning) at the hook. Delete the hook, or drop the
  machine-wide refusal if undecided signals should be ignored again.
- **Definition hash.** Written only when present, so a machine without it keeps its hash.

**Exhaustiveness becomes vacuous.** A machine-wide `RefuseOthers` decides every (state, signal) pair, so
`.Exhaustive()` is satisfied and SM027 and SM028 never fire. That proof is supplied by the machine-wide
fallback, not by per-state decisions: it says nothing about which pairs each state answers on purpose,
and a pair forgotten in any state is refused with the generic reason instead of reported. In an
exhaustive machine the generator says this once, with SM029 (Info). Keep `.Exhaustive()` if you want the
note; the per-pair coverage it used to prove is gone either way.

### Queries and diagrams

- `SignalsHandledIn(state)`: the signal types that have a transition from the state (unchanged).
- `SignalsEffectiveIn(state)`: those types, plus the signal types that have a transition from a composite
  state that contains it. The walk is innermost first, declaration order within each level, and a type
  already listed is not listed again. A flat machine returns the same list as `SignalsHandledIn(state)`.
  A host that builds "legal here" text from a leaf uses this query, so a transition hoisted onto a
  composite still appears. It does not change the definition hash.
- `SignalsRefusedIn(state)`: the types of the state's `.Refuse<T>()` rows, constant and dynamic.
- `RefusesOthers(state)`: whether the state declares `.RefuseOthers(...)`. A machine-wide one does not
  make it true for any state.
- `MachineRefusesOthers`: whether the machine declares a machine-wide `.RefuseOthers(...)`. It is the
  machine-level entry beside the per-state queries. No query synthesizes a row per state for it.
- Mermaid (`Mermaid` constant) and the Pele diagram draw a refusal as a line inside the state,
  `CloseDoor / refuse` or `others / refuse`, like `T / defer`. A refusal is never an arrow (an arrow is
  a transition). An ignored pair has no line at all.
- A machine-wide `RefuseOthers` is drawn once, as a machine-level note `«machine» others / refuse` to the
  left of the top region's initial state (Mermaid has no free-standing note). It adds no line to any state.

## Proving exhaustiveness: `.Exhaustive()`

A (state, signal) pair is **decided** when the state, or a state that contains it, has one of these
for the signal's type or a supertype of it:

- a transition that is always enabled: an unguarded row, or an `.Else()` row;
- a `.Defer<T>()`;
- a `.Refuse<T>(reason)` or `.Refuse<T>(reasonFactory)`;
- a `.RefuseOthers(...)`, which decides every type;
- or, for every state at once, a machine-wide `.RefuseOthers(...)` (see above: the proof is then the
  fallback's, not the states').

A group of guarded rows with no `.Else()` does not decide a pair: when every guard is false, the signal
is ignored. Add `.Else()`, or a `.Refuse<T>()` for the fallback.

| Machine | Undecided pair | Severity |
|---------|----------------|----------|
| without `.Exhaustive()` | SM028 | Warning (the signal is ignored; legal UML) |
| with `.Exhaustive()` | SM027 | Error (the machine is not generated) |

The generator reports one diagnostic per state and lists that state's undecided signal types. It checks
every state that can be the innermost active state:

- A composite state is not checked on its own. Its substates are checked, with the composite as their
  container.
- Final states are not checked.
- A submachine state is checked against its own rows and its containers. The generator cannot see the
  submachine's rows.
- In an orthogonal state, each region's states are checked against their own container chain. A signal
  that one region takes must therefore be decided in the sibling regions too. A `RefuseOthers` on the
  orthogonal state does that for every region.

To accept discards in a machine that is not exhaustive, set `dotnet_diagnostic.SM028.severity = none`
in `.editorconfig`, or wrap the chain in `#pragma warning disable SM028`. Suppression is only for a host
that accepts discards. A host that wants undecided signals refused declares a `RefuseOthers` (per state
or machine-wide) instead, and does not suppress SM028.

`.Exhaustive()` and `.Signals<...>()` are compile-time checks only. They change no generated dispatch
and do not change the definition hash.

### The signal universe

By default the universe is **inferred**: every signal type that the chain names in `.On<T>()`,
`.Defer<T>()` or `.Refuse<T>()`. The machine's own records (`InvariantViolated`,
`DoActivityCompleted`, `DoActivityFaulted`) are left out.

**Blind spot:** a signal type that no state mentions is not in the inferred universe. A machine that
forgot that type everywhere is not caught, and at run time the signal is ignored like any unknown
signal.

Declare the universe to close the gap:

```csharp
Machine.Named<Door, DoorLog>("door")
  .Exhaustive()
  .Signals<OpenDoor, CloseDoor, LockDoor, UnlockDoor, KnockDoor>()
  ...
```

`.Signals<...>()` takes up to eight types and can be called more than once. The universe is the union
of the declared types and the inferred ones. A signal sent at run time that is outside the universe is
still ignored, or refused by a `RefuseOthers`. In an exhaustive machine, `OnUnhandled` therefore runs
only for signals outside the universe, and with a machine-wide `RefuseOthers` it never runs.

## Diagnostics

| Id | Severity | Meaning |
|----|----------|---------|
| SM027 | Error | `.Exhaustive()` machine with an undecided pair |
| SM028 | Warning | undecided pair in a machine that is not exhaustive (the signal is ignored) |
| SM029 | Info | `RefuseOthers` in an exhaustive machine weakens the proof for its state; for a machine-wide one, the proof is the fallback's, not per-state decisions |
| SM030 | Warning | `.Refuse<T>()` behind an unguarded transition (or an `.Else()`) on T or a supertype of T: it never takes effect |
| SM023 | Error | a type refused twice, refused and deferred, or `RefuseOthers` declared twice (on a state or on the machine) |
| SM031 | Warning | a machine-wide `RefuseOthers` beside an `OnUnhandled` implementation: the hook can never run |
| SM012 | Error | a `.Refuse<T>()` reason that is not a non-empty compile-time constant |

## Submachines

In a machine that runs as a submachine (060-009), a refusal consumes the signal, the same as a
substate's refusal does. `DispatchAsSubmachine` answers `SubmachineResult.Refused`, and the reason is in
`SubmachineRefusal`. The containing state's own rows do not run, so a transition of the submachine state
on that signal does not fire. The containing machine reports the step as `Refused` with the
submachine's reason and raises `SignalRefused` once. The submachine raises neither event.

A signal the submachine ignores answers `NotHandled`. The containing state's own rows decide next, and
the signal is `Ignored` only when nothing in the containing machine decides it either.

## Example

`samples/ramani-aot-host/door-machine.cs` is an exhaustive machine with a declared universe. It uses
explicit refusals in one state and `RefuseOthers` in two. The host prints each step's outcome and
reason.
