#region Purpose
// What the locator returns for one located chain: the model (when the chain can be read) and the
// diagnostics found while reading it.
#endregion
#region Design
// TypeKey identifies the machine type (fully qualified, with arity) so the output stage can find a
// second chain in the same type (SM022). Model is null when the chain cannot generate (SM022 or an
// SM012/SM023 read failure); Diagnostics are reported either way. FilePath and Position order the
// chains deterministically, so "the first chain in a type" is stable across runs.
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
