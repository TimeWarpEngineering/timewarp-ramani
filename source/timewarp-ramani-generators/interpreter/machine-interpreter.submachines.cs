#region Purpose
// Reads 060-009's entry and exit points and the ViaEntry and ViaExit bindings of a submachine
// state.
#endregion
#region Design
// Phase 5: `.EntryPoint(name, to)` and `.ExitPoint(name)` on the machine builder (constant
// names, letters, digits and underscores, distinct, else SM023; an entry target must be a declared state);
// `.Submachine<TMachine>(id, s => ...)` on the machine or a state builder, read like `.State(id, s => ...)`
// with the machine type (a concrete class, else SM012); on a submachine state `.ViaEntry(name)` /
// `.ViaEntry(name, when)` (a guard read like a completion guard; a second reference to one point or a
// second unguarded one is SM023) and `.ViaExit(name, x => ...)`, whose lambda is one transition read
// through the sixth builder type, ExitTransitionBuilder (TriggerId -2 - k per (state, exit point), so
// each exit point's bindings group alone); `.ExitVia(name)` on a transition or completion builder (a
// target of kind ExitPoint, which must be a declared exit point, else SM023). ViaEntry or ViaExit on a
// state that is not a submachine state, and a region, deferral, invariant, doActivity, fault or
// violation row on one, are SM023 (Build throws). Whether the names exist on the submachine (SM017,
// SM018) and recursion (SM021) need the other machine's chain: RamaniGenerator.Resolve checks them.
// A named argument inside a lambda (`ParkChild(ctx, blocked: true)`) is not a capture: it names the
// callee's parameter (fixed in 060-009; it was reported as SM012).
//
// RejectedOnSubmachine:
// Region verbs on a submachine state break 14.5.9.8 submachine_or_regions; deferral,
// invariants and a doActivity on one are outside 060-009's scope. Build throws for each (SM023).
//
// DispatchConnectionPoint:
// `.EntryPoint(name, to)` and `.ExitPoint(name)` on the machine builder.
//
// DispatchViaEntry:
// `.ViaEntry(name)` or `.ViaEntry(name, when)` on a submachine state.
//
// DispatchViaExit:
// `.ViaExit(name, x => x.When(..).GoTo(..).Effect(..))` on a submachine state. The lambda's
// chain is one transition (ExitTransitionBuilder), completed when the lambda returns.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private static string? RejectedOnSubmachine(string method) => method switch
  {
    "State" or "Submachine" => "a substate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Initial" => "an initial pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Final" => "a final substate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "History" => "a history pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Region" => "a region (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Do" => "a doActivity (not supported on a submachine state, 060-009 scope)",
    "OnFault" => "a fault transition (not supported on a submachine state, 060-009 scope)",
    "OnViolation" => "a violation transition (not supported on a submachine state, 060-009 scope)",
    "Defer" => "a deferrable trigger (not supported on a submachine state, 060-009 scope)",
    "Invariant" => "a state invariant (not supported on a submachine state, 060-009 scope)",
    _ => null,
  };

  private void DispatchConnectionPoint(InvocationExpressionSyntax call, LocationInfo location, bool isEntry)
  {
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    int expected = isEntry ? 2 : 1;
    if (arguments.Count != expected)
    {
      Unreadable(location, isEntry ? "'EntryPoint' needs a name and a target state" : "'ExitPoint' needs a name");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "connection point name");
    string? target = isEntry ? ReadStateExpression(arguments[1].Expression)?.Name : null;
    if (name is null || isEntry && target is null)
    {
      return;
    }

    if (!IsConnectionPointName(name))
    {
      IllFormed
      (
        location,
        $"the connection point name '{name}' must start with a letter and hold only letters, digits and underscores; it names the " +
        "generated EnterVia_ and ExitedVia_ members (Build throws)"
      );
      return;
    }

    if (ConnectionPoints.Any(existing => existing.Name == name))
    {
      IllFormed
      (
        location,
        $"the connection point '{name}' is declared twice (UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return;
    }

    ConnectionPoints.Add(new ConnectionPointModel(name, target, location));
  }

  private static bool IsConnectionPointName(string name) =>
    name.Length > 0 && char.IsLetter(name[0]) && name.All(static c => char.IsLetterOrDigit(c) || c == '_');

  private void DispatchViaEntry(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count is not (1 or 2))
    {
      Unreadable(location, "'ViaEntry' needs an entry point name and an optional guard");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "entry point name");
    ActivityModel? guard = arguments.Count == 2 ? ReadActivity(arguments[1].Expression, ActivityRole.Guard) : null;
    if (name is null || arguments.Count == 2 && guard is null)
    {
      return;
    }

    if (state.SubmachineType is null)
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' is not a submachine state; only submachine States can have connection point references " +
        "(UML 2.5.1 14.5.9.8 submachine_states, Build throws)"
      );
      return;
    }

    if (state.Entries.Any(existing => existing.Name == name))
    {
      IllFormed(location, $"submachine state '{state.Name}' already references entry point '{name}' (UML 2.5.1 7.8.10 members_distinguishable)");
      return;
    }

    if (guard is null && state.Entries.FirstOrDefault(static existing => existing.Guard is null) is EntryReferenceModel unguarded)
    {
      IllFormed
      (
        location,
        $"submachine state '{state.Name}' already has the unguarded entry reference '{unguarded.Name}', which '{name}' would overlap; " +
        "guard one of them (Ramani fails fast instead of choosing arbitrarily, UML 2.5.1 14.2.3.9.4; Build throws)"
      );
      return;
    }

    state.Entries.Add(new EntryReferenceModel(name, guard, location));
  }

  private void DispatchViaExit(InvocationExpressionSyntax call, LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, "'ViaExit' needs an exit point name and a lambda that configures the transition");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "exit point name");
    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    if (state.SubmachineType is null && state.Name is not null)
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' is not a submachine state; only submachine States can have connection point references " +
        "(UML 2.5.1 14.5.9.8 submachine_states, Build throws)"
      );
      return;
    }

    if (name is null)
    {
      return;
    }

    string source = state.Name ?? string.Empty;
    if (!ViaExitTriggerIds.TryGetValue((source, name), out int triggerId))
    {
      triggerId = -2 - ViaExitTriggerIds.Count;
      ViaExitTriggerIds.Add((source, name), triggerId);
    }

    PendingTransition transition = new(source, signalType: null, triggerId, location)
    {
      IsReadable = state.Name is not null,
      ViaExitPoint = name,
    };
    string? savedPrevious = PreviousCall;
    CurrentTransition = transition;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax inner in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(inner);
      if (IsStopped)
      {
        return;
      }
    }

    PreviousCall = savedPrevious;
    if (CurrentTransition == transition)
    {
      DispatchTransitionDone(location);
    }

    CurrentTransition = null;
  }

  private string? ReadConstantName(ExpressionSyntax argument, string what)
  {
    if (SemanticModel.GetConstantValue(argument, CancellationToken) is { HasValue: true, Value: string name } && name.Length > 0)
    {
      return name;
    }

    Unreadable(LocationInfo.From(argument), $"the {what} '{argument}' must be a non-empty compile-time constant string");
    return null;
  }
}
