#region Purpose
// Emits the (state, signal) dispatch switch, SignalsHandledIn and SignalsEffectiveIn, with the naming
// helpers the dispatch and fire code share (transition groups, Fire and member names, effect calls).
#endregion
#region Design
// Guards, internal transitions, choice and junction. The transitions of one state on one
// signal type form a group, one `case` of the dispatch switch:
// - a group of one unguarded transition that is not into a junction is emitted inline; for an
//   external transition to a state that is the phase-1 code, so a phase-1 machine emits the same code;
// - any other group calls `Fire<Source>On<Signal>(signal)`, which evaluates every guard of the
//   group first (guards are pure, 14.2.3.8), throws when more than one transition is enabled
//   (Ramani's fail-fast for 14.2.3.9.4, before any exit runs, so the state is unchanged), fires
//   the enabled one, falls back to the Else transition, and returns false when none is enabled.
//   On false the dispatch loop tries the signal's next compatible listed type, then OnUnhandled
//   (the signal is discarded, 14.2.3.9.1).
// - Task 008: at each level, after its rows, ExplicitRefusalOf(level, signal) answers a `.Refuse<T>()`
//   (Refused, with the reason); after every level, DefaultRefusalOf(State, signal) answers the innermost
//   `.RefuseOthers(...)`. Only then is the signal Ignored: OnUnhandled runs and SignalIgnored is raised,
//   once per signal, never once per level (machine-emitter.refusals.cs). Task 012: a machine-wide
//   `.RefuseOthers(...)` answers after DefaultRefusalOf, and the Ignored path is then not emitted.
// - internal transition: only the effect runs; no Exit_ or Enter_ call (14.2.3.8.1).
//
// EmitSignalsEffectiveIn:
// The signals a state or a composite that contains it handles. A flat machine delegates to
// SignalsHandledIn and emits no extra arrays. A hierarchical or orthogonal machine precomputes one
// array per state that has any, innermost first, declaration order within each level, duplicates dropped.
//
// EmitDispatch:
// The dispatch switch holds signal rows only (completion and violation transitions are
// fired by the pump). With the phase-4 pump, Dispatch returns the step outcome, and a level with no
// enabled transition defers the signal when that level defers it, before any container is tried
// (StateBuilder Design: transition before deferral, innermost first).
// 14.2.3.9.4: the innermost active state's transitions first, then each container's.
// An active submachine sees the signal before its state's own rows (14.2.3.4.7).
// a submachine's refusal is this machine's step outcome, with its reason;
// the containing state's rows do not run (the submachine consumed the signal).
// A state's explicit refusals come after its transitions and before its deferral.
// RefuseOthers is the default arm, consulted after the whole active chain.
// The machine-wide RefuseOthers answers last, so no signal is Ignored.
// A discarded signal is committed before the hook runs; a throwing hook does
// not park it for a second delivery.
// As a submachine, an unhandled signal falls through to the containing state's rows.
//
// IsInline:
// One unguarded transition that always fires is emitted inline in the dispatch switch; an external
// one to a state is the phase-1 shape, unchanged from then. A junction can be not enabled, so
// it always goes through a Fire method.
//
// EffectCall:
// The effect call of one row, or null when it has none. A completion effect takes the context only.
//
// CompletionMemberName:
// `<Source>Completion<Role>`, with the row index when the state has several completion
// transitions. No "On", so it cannot clash with the members of a signal type named Completion.
//
// CompletionFireName:
// A `.ViaExit` group fires through Fire<Source>ExitVia_<point>, a completion group through Fire<Source>Completion.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitSignalsHandledIn(Writer writer, StateModel[] states, TransitionModel[] transitions, string state)
  {
    writer.Line("/// <summary>Returns the signal types that have a transition from <paramref name=\"state\"/>.</summary>");
    writer.Line("/// <param name=\"state\">The state.</param>");
    writer.Line("/// <returns>The handled signal types, in declaration order; empty for a final state.</returns>");
    writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<global::System.Type> SignalsHandledIn({state} state) => state switch");
    writer.Open();
    foreach (StateModel stateModel in states)
    {
      if (transitions.Any(transitionModel => transitionModel.Source == stateModel.Name && transitionModel.IsSignalRow))
      {
        writer.Line($"{state}.{stateModel.Name} => {stateModel.Name}HandledSignals,");
      }
    }

    writer.Line("_ => global::System.Array.Empty<global::System.Type>(),");
    writer.Close(";");
    writer.Blank();
  }

  private static void EmitSignalsEffectiveIn(Writer writer, StateModel[] states, TransitionModel[] transitions, TriggerModel[] triggers, string state)
  {
    if (!states.Any(static stateModel => stateModel.Parent is not null))
    {
      EmitSignalsEffectiveInDoc(writer);
      writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<global::System.Type> SignalsEffectiveIn({state} state) => SignalsHandledIn(state);");
      writer.Blank();
      return;
    }

    Dictionary<string, StateModel> byName = states.ToDictionary(static stateModel => stateModel.Name);
    List<StateModel> listed = [];
    foreach (StateModel stateModel in states)
    {
      string[] types = EffectiveSignalTypes(stateModel.Name, byName, transitions, triggers);
      if (types.Length == 0)
      {
        continue;
      }

      listed.Add(stateModel);
      string joined = string.Join(", ", types.Select(static type => $"typeof({type})"));
      writer.Line($"private static readonly global::System.Type[] {stateModel.Name}EffectiveSignals = new global::System.Type[] {{ {joined} }};");
    }

    if (listed.Count > 0)
    {
      writer.Blank();
    }

    EmitSignalsEffectiveInDoc(writer);
    writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<global::System.Type> SignalsEffectiveIn({state} state) => state switch");
    writer.Open();
    foreach (StateModel stateModel in listed)
    {
      writer.Line($"{state}.{stateModel.Name} => {stateModel.Name}EffectiveSignals,");
    }

    writer.Line("_ => global::System.Array.Empty<global::System.Type>(),");
    writer.Close(";");
    writer.Blank();
  }

  private static void EmitSignalsEffectiveInDoc(Writer writer)
  {
    writer.Line("/// <summary>Returns the signal types that have a transition from <paramref name=\"state\"/> or from a composite state that contains it.</summary>");
    writer.Line("/// <param name=\"state\">The state.</param>");
    writer.Line("/// <returns>The effective signal types, innermost first, declaration order within each level, with duplicates removed.</returns>");
  }

  private static string[] EffectiveSignalTypes
  (
    string name,
    Dictionary<string, StateModel> byName,
    TransitionModel[] transitions,
    TriggerModel[] triggers
  )
  {
    List<string> types = [];
    HashSet<string> seen = [];
    for (string? level = name; level is not null; level = byName[level].Parent)
    {
      foreach (string type in HandledTypeNames(level, transitions, triggers))
      {
        if (seen.Add(type))
        {
          types.Add(type);
        }
      }
    }

    return types.ToArray();
  }

  private static IEnumerable<string> HandledTypeNames(string source, TransitionModel[] transitions, TriggerModel[] triggers) =>
    transitions
      .Where(transitionModel => transitionModel.Source == source && transitionModel.IsSignalRow)
      .Select(transitionModel => triggers[transitionModel.TriggerId].SignalTypeName)
      .Distinct();

  private static void EmitDispatch(Writer writer, MachineModel machineModel, TransitionModel[] transitions, TriggerModel[] triggers, string state, MachineHierarchy? machineHierarchy)
  {
    TransitionModel[] signalRows = transitions.Where(static transitionModel => transitionModel.IsSignalRow).ToArray();
    bool isPump = machineModel.DispatchReturnsOutcome;
    bool hasExplicitRefusals = HasExplicitRefusals(machineModel);
    string taken = isPump ? $"return {OutcomeType}.Taken;" : "return true;";
    writer.Line(isPump ? $"private {OutcomeType} Dispatch({SignalType} signal)" : $"private bool Dispatch({SignalType} signal)");
    writer.Open();
    if (signalRows.Length > 0 || machineModel.HasDeferrals || machineModel.HasSubmachineStates || hasExplicitRefusals)
    {
      if (machineHierarchy is not null)
      {
        writer.Line($"for ({state}? level = State; level is {state} source; level = ParentOf(source))");
        writer.Open();
      }

      if (machineModel.HasSubmachineStates)
      {
        writer.Line($"if (DispatchSubmachine({(machineHierarchy is null ? "State" : "source")}, signal, out string? submachineRefusal))");
        writer.Open();
        writer.Line($"return submachineRefusal is string submachineReason ? Refuse(signal, submachineReason) : {OutcomeType}.Taken;");
        writer.Close();
        if (signalRows.Length > 0)
        {
          writer.Blank();
        }
      }

      if (signalRows.Length > 0)
      {
        writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0; signalId = NextSignalIdOf(signal, signalId))");
        writer.Open();
        writer.Line(machineHierarchy is null ? "switch (State, signalId)" : "switch (source, signalId)");
        writer.Open();
        foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(signalRows))
        {
          TriggerModel triggerModel = triggers[groupGrouping.Key.TriggerId];
          TransitionModel[] rows = groupGrouping.ToArray();
          writer.Line($"case ({state}.{groupGrouping.Key.Source}, {triggerModel.ConstName}):");
          writer.Indent();
          if (IsInline(rows))
          {
            EmitFireRow(writer, machineModel, rows, 0, triggerModel, targetVariable: null, machineHierarchy, $"({triggerModel.SignalTypeName})signal");
            writer.Line(taken);
          }
          else
          {
            writer.Line($"if ({FireName(groupGrouping.Key.Source, triggerModel)}(({triggerModel.SignalTypeName})signal))");
            writer.Open();
            writer.Line(taken);
            writer.Close();
            writer.Blank();
            writer.Line("break;");
          }

          writer.Outdent();
        }

        writer.Close();
        writer.Close();
      }

      if (hasExplicitRefusals)
      {
        if (signalRows.Length > 0 || machineModel.HasSubmachineStates)
        {
          writer.Blank();
        }

        writer.Line($"if (ExplicitRefusalOf({(machineHierarchy is null ? "State" : "source")}, signal) is string refusal)");
        writer.Open();
        writer.Line("return Refuse(signal, refusal);");
        writer.Close();
      }

      if (machineModel.HasDeferrals)
      {
        if (signalRows.Length > 0 || hasExplicitRefusals)
        {
          writer.Blank();
        }

        string level = machineHierarchy is null ? "State" : "source";
        writer.Line($"if (Defers({level}, signal))");
        writer.Open();
        writer.Line($"Defer(signal, {level});");
        writer.Line($"return {OutcomeType}.Deferred;");
        writer.Close();
      }

      if (machineHierarchy is not null)
      {
        writer.Close();
      }

      writer.Blank();
    }

    if (machineModel.HasRefuseOthers)
    {
      writer.Line("if (DefaultRefusalOf(State, signal) is string otherwise)");
      writer.Open();
      writer.Line("return Refuse(signal, otherwise);");
      writer.Close();
      writer.Blank();
    }

    if (machineModel.MachineRefuseOthersActivityModel is ActivityModel machineWideActivityModel)
    {
      writer.Line(MachineRefusal(machineWideActivityModel, "State"));
      writer.Close();
      writer.Blank();
      return;
    }

    if (machineModel.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    if (machineModel.HasSubmachineProtocol)
    {
      writer.Line("if (!IsSubmachine)");
      writer.Open();
      writer.Line("OnUnhandled(signal, State);");
      writer.Line(IgnoredEvent(machineModel));
      writer.Close();
      writer.Blank();
    }
    else
    {
      writer.Line("OnUnhandled(signal, State);");
      writer.Line(IgnoredEvent(machineModel));
    }

    writer.Line(isPump ? $"return {OutcomeType}.Ignored;" : "return false;");
    writer.Close();
    writer.Blank();
  }

  private static string ConflictException(string nameText, string where, string signal) =>
    $"new global::System.InvalidOperationException(\"Machine '{nameText}': in {where}, more than one transition on {signal} is enabled. " +
    "Guards of one source on one trigger must be mutually exclusive; Ramani fails fast instead of choosing arbitrarily " +
    "(UML 2.5.1 14.2.3.9.3, 14.2.3.9.4).\")";

  private static IEnumerable<IGrouping<(string Source, int TriggerId), TransitionModel>> Groups(TransitionModel[] transitions) =>
    transitions.GroupBy(static transitionModel => (transitionModel.Source, transitionModel.TriggerId));

  private static bool IsInline(TransitionModel[] rows) =>
    rows.Length == 1
    && rows[0].IsSignalRow
    && rows[0] is { GuardActivityModel: null, IsElse: false }
    && rows[0].TransitionTargetKind != TransitionTargetKind.Junction;

  private static string SignalStem(TriggerModel triggerModel) => triggerModel.ConstName.Substring(0, triggerModel.ConstName.Length - "SignalId".Length);

  private static string FireName(string source, TriggerModel triggerModel) => $"Fire{source}On{SignalStem(triggerModel)}";

  private static string MemberName(TransitionModel[] rows, int index, TriggerModel triggerModel, string role) =>
    $"{rows[index].Source}On{SignalStem(triggerModel)}{role}{(rows.Length > 1 ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty)}";

  private static string? EffectCall(TransitionModel[] rows, int i, TriggerModel? triggerModel, string signal) => rows[i].EffectActivityModel switch
  {
    ActivityModel effectActivityModel when triggerModel is null => $"{CallTarget(effectActivityModel, CompletionMemberName(rows, i, "Effect"))}(MachineContext);",
    ActivityModel effectActivityModel => $"{CallTarget(effectActivityModel, MemberName(rows, i, triggerModel, "Effect"))}(MachineContext, {signal});",
    _ => null,
  };

  private static string CompletionMemberName(TransitionModel[] rows, int index, string role) =>
    $"{rows[index].Source}{(rows[index].ViaExitPoint is string exitPoint ? "ExitVia_" + exitPoint : "Completion")}{role}" +
    $"{(rows.Length > 1 ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty)}";

  private static string CompletionFireName(TransitionModel rowTransitionModel) =>
    rowTransitionModel.ViaExitPoint is string exitPoint ? $"Fire{rowTransitionModel.Source}ExitVia_{exitPoint}" : $"Fire{rowTransitionModel.Source}Completion";
}
