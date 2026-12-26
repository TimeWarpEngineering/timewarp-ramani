#region Purpose
// One unmatched step in a coverage report.
#endregion
#region Design
// Steps are grouped by Description, so a pattern every trace repeats (a discard the traces check on
// purpose) is listed once with its Count. Before and Step are the first occurrence, kept so a caller
// can look at the configuration and signal behind the line.
#endregion

namespace TimeWarp.Ramani;

public sealed record TraceCoverageStep(string Description, MachineConfiguration BeforeMachineConfiguration, MachineStep MachineStep, int Count);
