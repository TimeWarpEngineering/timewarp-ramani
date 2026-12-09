#region Purpose
// Diagnostic descriptors for task 008, refusals and pair exhaustiveness (SM027, SM028, SM029, SM030), and
// task 012's SM031 (an OnUnhandled hook a machine-wide RefuseOthers makes dead).
#endregion
#region Design
// A class of its own beside RamaniDiagnostics (whose Design lists every id), so that file stays under
// the repository's 500-line limit. Separate class, not a partial: RamaniDiagnostics.ById reads these
// fields in a static initializer, and C# does not order static initializers across partial files.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class RefusalDiagnostics
{
  private const string Category = "TimeWarp.Ramani";

  public static readonly DiagnosticDescriptor UndecidedPairInExhaustiveMachineDiagnosticDescriptor = new
  (
    id: "SM027",
    title: "Exhaustive machine leaves a (state, signal) pair undecided",
    messageFormat: "Machine '{0}' is .Exhaustive(), but state '{1}' does not decide {2}: no transition, deferral or refusal of the state " +
      "or of a state that contains it matches, so the signal would be ignored (UML 2.5.1 14.2.3.9.1). Add a transition, .Defer<T>(), " +
      ".Refuse<T>(reason) or .RefuseOthers(reason).",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UndecidedPairDiagnosticDescriptor = new
  (
    id: "SM028",
    title: "A (state, signal) pair is undecided and the signal is ignored",
    messageFormat: "Machine '{0}': state '{1}' does not decide {2}: no transition, deferral or refusal of the state or of a state that " +
      "contains it matches, so the signal is ignored (UML 2.5.1 14.2.3.9.1). Decide it with .Refuse<T>(reason) or .RefuseOthers(reason), " +
      "or call .Exhaustive() to make this an error.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor RefuseOthersWeakensProofDiagnosticDescriptor = new
  (
    id: "SM029",
    title: "RefuseOthers weakens the exhaustiveness proof",
    messageFormat: "Machine '{0}': RefuseOthers on {1} decides every remaining signal with one generic reason, so {2}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Info,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DeadRefusalDiagnosticDescriptor = new
  (
    id: "SM030",
    title: "Refused signal is always handled by a transition",
    messageFormat: "Machine '{0}': state '{1}' refuses {2} but handles {4} with {3}, which is always enabled and is tried first, so the " +
      "refusal never takes effect. Guard the transition or remove .Refuse.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DeadOnUnhandledDiagnosticDescriptor = new
  (
    id: "SM031",
    title: "OnUnhandled can never run beside a machine-wide RefuseOthers",
    messageFormat: "Machine '{0}' declares a machine-wide RefuseOthers, which refuses every signal no state decides, so its OnUnhandled hook " +
      "on '{1}' can never run. Remove OnUnhandled, or remove the machine-wide RefuseOthers to let undecided signals be ignored.",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );
}
