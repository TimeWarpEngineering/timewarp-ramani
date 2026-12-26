#region Purpose
// The model, when available, and diagnostics for one chain found by the locator.
#endregion
#region Design
// TypeKey identifies the machine type (fully qualified, with arity) so the output stage can find a
// second chain in the same type (SM022). MachineModel is null for a placement failure (SM022) or
// when TState is not a concrete enum (SM012).
// A stopped read still returns a model with empty lists and error diagnostics, so callers must
// check the diagnostics. FilePath and Position order the chains deterministically, so "the first
// chain in a type" is stable across runs.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record MachineExtraction
(
  string? TypeKey,
  string FilePath,
  int Position,
  MachineModel? MachineModel,
  EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray
);
