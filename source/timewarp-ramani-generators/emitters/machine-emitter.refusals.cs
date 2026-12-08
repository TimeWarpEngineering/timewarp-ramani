#region Purpose
// Emits the task 008 surface: the SignalIgnored and SignalRefused events, SignalsRefusedIn and
// RefusesOthers, and, for a machine with refusals, the Refuse step helper, ExplicitRefusalOf,
// DefaultRefusalOf and the RefuseOthers reason methods.
#endregion
#region Design
// Every machine gets the two events and the two queries, so a host can subscribe and ask the same way
// whatever the machine declares (a machine without refusals never raises SignalRefused, and its
// queries answer empty and false). The rest is emitted only for a machine with refusals
// (MachineModel.HasRefusals), whose Dispatch then returns the step outcome even without the
// run-to-completion pump (DispatchReturnsOutcome): Refused is a third answer beside Taken and Ignored.
//
// Dispatch order (decisions in TimeWarp.Ramani's state-builder.refusals.cs):
// - at each level of the active chain, innermost first: the level's transitions, then
//   ExplicitRefusalOf(level, signal) (a `.Refuse<T>()` of that level, most specific type first, as a
//   switch with the constant reasons, or an instance method that calls a context factory when any
//   row is dynamic), then the level's deferral;
// - after every level: DefaultRefusalOf(State, signal), the reason of the innermost active state that
//   declares `.RefuseOthers(...)` (an instance method, the factory reads the context);
// - only then the signal is Ignored: OnUnhandled, then SignalIgnored.
// Orthogonal machines: Plan treats a level that refuses explicitly like a level that defers
// (the walk stops there, and a container transition that would exit it is dropped). With no transition
// left: a deferral wins (the signal is kept), then the first explicit refusal, then DefaultRefusalOf
// for each active leaf in configuration order, then Ignored.
//
// Task 012: after DefaultRefusalOf, the machine-wide RefuseOthers (MachineModel.MachineRefuseOthers)
// answers whatever is left, with MachineRefusalReason(context, state, signal), where state is the
// innermost active state (State), or in an orthogonal machine the first active leaf. Dispatch then never
// reaches the Ignored path, so it is not emitted (OnUnhandled is still declared, for a host's build; the
// generator reports SM031 when the host implements it). MachineRefusesOthers, emitted on every machine
// beside RefusesOthers(state), answers for the machine; the per-state queries never synthesize a row.
//
// Refuse(signal, reason) commits the signal (ReleasedInFlight, 060-007 review M9), records the reason
// for the step report (StepRefusal, read by NotifyStep into MachineStep.Reason), raises SignalRefused
// and returns Refused. As a submachine neither event is raised. Ignored answers NotHandled,
// and the containing state's rows decide. Refused answers SubmachineResult.Refused with the reason in
// SubmachineRefusal (review M3): the signal is consumed, the containing state's rows do not run, and
// the containing machine calls its own Refuse, so its step reports Refused with the reason and it
// raises SignalRefused once. HasRefuseStep (HasRefusals or a submachine state) emits StepRefusal and
// Refuse for that. WouldDefer asks ExplicitRefusalOf before Defers at each level, as Dispatch does
// (review M2), so a full deferred queue does not throw for a signal Dispatch would refuse.
//
// EmitRefusalSurface:
// Declared on every machine so a host subscribes the same way; this one never raises it.
//
// RefusalArm:
// A constant arm is a literal. A dynamic arm calls the factory with the context. Index is the
// declaration index, so the generated method name stays stable when rank reorders the switch.
//
// MachineRefusal:
// The machine-wide refusal, the last answer of Dispatch; leaf is the state the factory gets.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private const string RefusalReasonMember = $"Reason = outcome == {OutcomeType}.Refused ? StepRefusal : null";

  private static bool HasExplicitRefusals(MachineModel model) => model.States.Any(static state => state.Refusals.Length > 0);

  private static string IgnoredEvent(MachineModel model) => "RaiseIgnored(signal);";

  private static void EmitRefusalSurface(Writer writer, MachineModel model, string state, bool isHierarchical)
  {
    string context = model.ContextTypeName;
    StateModel[] states = model.States.ToArray();
    writer.Line("/// <summary>Raised when a dispatched signal is ignored: no transition, deferral or refusal of any active state decided it (UML 2.5.1 14.2.3.9.1).</summary>");
    writer.Line($"public event global::System.Action<global::TimeWarp.Ramani.IgnoredSignal<{context}>>? SignalIgnored;");
    writer.Blank();
    writer.Line("/// <summary>Raised when a dispatched signal is refused by a Refuse or RefuseOthers row; the payload carries the reason.</summary>");
    if (!model.HasRefuseStep)
    {
      writer.Line("#pragma warning disable CS0067");
    }

    writer.Line($"public event global::System.Action<global::TimeWarp.Ramani.RefusedSignal<{context}>>? SignalRefused;");
    if (!model.HasRefuseStep)
    {
      writer.Line("#pragma warning restore CS0067");
    }

    writer.Blank();

    writer.Line($"private void RaiseIgnored({SignalType} signal)");
    writer.Open();
    writer.Line($"if (SignalIgnored is global::System.Action<global::TimeWarp.Ramani.IgnoredSignal<{context}>> handler)");
    writer.Open();
    writer.Line($"handler(new global::TimeWarp.Ramani.IgnoredSignal<{context}>(signal, Configuration, MachineContext));");
    writer.Close();
    writer.Close();
    writer.Blank();

    StateModel[] refusing = states.Where(static s => s.Refusals.Length > 0).ToArray();
    foreach (StateModel s in refusing)
    {
      string types = string.Join(", ", s.Refusals.Select(static refusal => $"typeof({refusal.SignalTypeName})"));
      writer.Line($"private static readonly global::System.Type[] {s.Name}RefusedSignals = new global::System.Type[] {{ {types} }};");
    }

    if (refusing.Length > 0)
    {
      writer.Blank();
    }

    writer.Line("/// <summary>Returns the signal types <paramref name=\"state\"/> refuses with an explicit Refuse row (not its transitions, not RefuseOthers).</summary>");
    writer.Line("/// <param name=\"state\">The state.</param>");
    writer.Line("/// <returns>The refused signal types, in declaration order.</returns>");
    writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<global::System.Type> SignalsRefusedIn({state} state) => state switch");
    writer.Open();
    foreach (StateModel s in refusing)
    {
      writer.Line($"{state}.{s.Name} => {s.Name}RefusedSignals,");
    }

    writer.Line("_ => global::System.Array.Empty<global::System.Type>(),");
    writer.Close(";");
    writer.Blank();

    string[] others = states.Where(static s => s.RefuseOthers is not null).Select(s => $"{state}.{s.Name}").ToArray();
    writer.Line("/// <summary>Returns whether <paramref name=\"state\"/> declares RefuseOthers, so it refuses every signal nothing else decides.</summary>");
    writer.Line("/// <param name=\"state\">The state.</param>");
    writer.Line("/// <returns>True when the state refuses others.</returns>");
    writer.Line(others.Length == 0
      ? $"public static bool RefusesOthers({state} state) => false;"
      : $"public static bool RefusesOthers({state} state) => state is {string.Join(" or ", others)};");
    writer.Blank();

    writer.Line("/// <summary>Gets whether the machine declares a machine-wide RefuseOthers, so it refuses every signal no active state decides (task 012).</summary>");
    writer.Line($"public static bool MachineRefusesOthers => {(model.MachineRefuseOthers is null ? "false" : "true")};");
    writer.Blank();

    if (!model.HasRefuseStep)
    {
      return;
    }

    writer.Line("private string? StepRefusal;");
    writer.Blank();
    writer.Line($"private {OutcomeType} Refuse({SignalType} signal, string reason)");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("StepRefusal = reason;");
    string handlerType = $"global::System.Action<global::TimeWarp.Ramani.RefusedSignal<{context}>>";
    writer.Line(model.HasSubmachineProtocol
      ? $"if (!IsSubmachine && SignalRefused is {handlerType} handler)"
      : $"if (SignalRefused is {handlerType} handler)");
    writer.Open();
    writer.Line($"handler(new global::TimeWarp.Ramani.RefusedSignal<{context}>(signal, Configuration, MachineContext, reason));");
    writer.Close();
    writer.Blank();

    writer.Line($"return {OutcomeType}.Refused;");
    writer.Close();
    writer.Blank();

    if (refusing.Length > 0)
    {
      bool hasDynamicRefusal = refusing.Any(static s => s.Refusals.Any(static refusal => refusal.ReasonFactory is not null));
      writer.Line("// The explicit refusal of one state (not its containers), most specific type first.");
      writer.Line($"{(hasDynamicRefusal ? "private" : "private static")} string? ExplicitRefusalOf({state} state, {SignalType} signal) => state switch");
      writer.Open();
      foreach (StateModel s in refusing)
      {
        IEnumerable<string> arms = s.Refusals
          .Select(static (refusal, index) => (Refusal: refusal, Index: index))
          .OrderByDescending(static pair => pair.Refusal.Rank)
          .ThenBy(static pair => pair.Index)
          .Select(pair => RefusalArm(s, pair.Refusal, pair.Index));
        writer.Line($"{state}.{s.Name} => signal switch {{ {string.Join(", ", arms)}, _ => null }},");
      }

      writer.Line("_ => null,");
      writer.Close(";");
      writer.Blank();
      if (hasDynamicRefusal)
      {
        foreach (StateModel s in refusing)
        {
          for (int index = 0; index < s.Refusals.Length; index++)
          {
            EmitBehaviorMethod(writer, s.Refusals[index].ReasonFactory, ExplicitRefusalFactoryName(s, index), [context], "string");
          }
        }
      }
    }

    if (model.MachineRefuseOthers is ActivityModel machineWide)
    {
      EmitBehaviorMethod(writer, machineWide, MachineRefusalReasonName, [context, state, SignalType], "string");
    }

    StateModel[] defaults = states.Where(static s => s.RefuseOthers is not null).ToArray();
    if (defaults.Length == 0)
    {
      return;
    }

    writer.Line("// The RefuseOthers reason of the innermost state of the chain that declares one, or null.");
    if (isHierarchical)
    {
      writer.Line($"private string? DefaultRefusalOf({state} state, {SignalType} signal)");
      writer.Open();
      writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
      writer.Open();
      writer.Line("switch (source)");
      writer.Open();
      foreach (StateModel s in defaults)
      {
        writer.Line($"case {state}.{s.Name}:");
        writer.Indent();
        writer.Line($"return {CallTarget(s.RefuseOthers!, RefusalReasonName(s))}(MachineContext, signal);");
        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("return null;");
      writer.Close();
    }
    else
    {
      writer.Line($"private string? DefaultRefusalOf({state} state, {SignalType} signal) => state switch");
      writer.Open();
      foreach (StateModel s in defaults)
      {
        writer.Line($"{state}.{s.Name} => {CallTarget(s.RefuseOthers!, RefusalReasonName(s))}(MachineContext, signal),");
      }

      writer.Line("_ => null,");
      writer.Close(";");
    }

    writer.Blank();
    foreach (StateModel s in defaults)
    {
      EmitBehaviorMethod(writer, s.RefuseOthers, RefusalReasonName(s), [context, SignalType], "string");
    }
  }

  private static string RefusalReasonName(StateModel state) => $"{state.Name}RefusalReason";

  private static string ExplicitRefusalFactoryName(StateModel state, int index) =>
    $"{state.Name}ExplicitRefusal{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

  private static string RefusalArm(StateModel state, RefusalModel refusal, int index) =>
    refusal.ReasonFactory is ActivityModel factory
      ? $"{refusal.SignalTypeName} => {CallTarget(factory, ExplicitRefusalFactoryName(state, index))}(MachineContext)"
      : $"{refusal.SignalTypeName} => {SymbolDisplay.FormatLiteral(refusal.Reason!, quote: true)}";

  private const string MachineRefusalReasonName = "MachineRefusalReason";

  private static string MachineRefusal(ActivityModel machineWide, string leaf) =>
    $"return Refuse(signal, {CallTarget(machineWide, MachineRefusalReasonName)}(MachineContext, {leaf}, signal));";
}
