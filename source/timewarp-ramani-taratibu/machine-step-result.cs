#region Purpose
// The Result of one machine step row in a Taratibu journal.
#endregion
#region Design
// 060-005: the brief's { DefinitionHash, Signal, ActiveConfiguration } plus example.md's Outcome.
// Outcome is accepted: an internal transition can leave the configuration unchanged, so "Ignored"
// cannot be derived by comparing a row with the previous one, and a row per received signal keeps
// step numbers equal to the count of signals received. Signal is null on the Started row (step 0).
// ActiveConfiguration is Ramani's MachineConfiguration, so the row carries its history slots
// (060-006: `activeConfiguration.history`, empty for a flat machine; a row without the member reads
// back with none).
// 060-007: Deferred is the deferred queue after the step, oldest first, as SignalRecords (the host's
// payload contract writes each one, as for Signal). It sits beside ActiveConfiguration rather than in
// it, because MachineConfiguration stays state names only (see StateBuilder Design in TimeWarp.Ramani).
// Violations are the invariant violations the step handled (state and invariant names). Both are null
// when empty, so a row without them serializes, and hashes, exactly as before.
// Task 008: Reason is the refusal reason of a Refused step (MachineStep.Reason), null otherwise, so a
// row without a refusal serializes and hashes as before. Outcome Ignored keeps the wire name
// "Discarded" it had before the rename (MachineStepOutcome Design), so older rows read back.
// Serialized only through MachineJournalJsonContext (source-generated, AOT-safe). ResultHash is
// ProvenanceHash.Sha256Hex over that contract.
#endregion

namespace TimeWarp.Ramani.Taratibu;

/// <summary>
/// The journaled result of one run-to-completion step.
/// </summary>
/// <param name="DefinitionHash">The machine definition hash the step ran under.</param>
/// <param name="Signal">The dispatched signal; null for the Started step.</param>
/// <param name="ActiveConfiguration">The active configuration after the step.</param>
/// <param name="Outcome">What the step did.</param>
public sealed record MachineStepResult(
  string DefinitionHash,
  SignalRecord? Signal,
  MachineConfiguration ActiveConfiguration,
  MachineStepOutcome Outcome,
  IReadOnlyList<SignalRecord>? Deferred = null,
  IReadOnlyList<ViolationRecord>? Violations = null,
  string? Reason = null);

/// <summary>
/// One invariant violation a journaled step handled (060-007).
/// </summary>
/// <param name="State">The name of the state whose invariant failed.</param>
/// <param name="Invariant">The declared name of the invariant.</param>
public sealed record ViolationRecord(string State, string Invariant);
