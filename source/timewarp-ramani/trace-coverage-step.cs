#region Purpose
// One observed step a TraceCoverage report lists: a step no declaration explains, or one that several
// declarations explain equally well (task 027).
#endregion
#region Design
// Steps are grouped by Description, so a pattern every trace repeats (a discard the traces check on
// purpose) is listed once with its Count. Before and Step are the first occurrence, kept so a caller
// can look at the configuration and signal behind the line.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// An observed step that a <see cref="TraceCoverageReport"/> lists.
/// </summary>
/// <param name="Description">The step and why it is listed, for example <c>Backlog + MoveInProgress: ignored</c>.</param>
/// <param name="Before">The active configuration before the first occurrence.</param>
/// <param name="Step">The first occurrence.</param>
/// <param name="Count">How many observed steps had this description.</param>
public sealed record TraceCoverageStep(string Description, MachineConfiguration Before, MachineStep Step, int Count);
