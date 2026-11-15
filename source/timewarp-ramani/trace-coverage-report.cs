#region Purpose
// The result of a TraceCoverage: what the observed traces left unexercised in a machine's declaration,
// and which observed steps the declaration does not explain (task 027).
#endregion
#region Design
// Five lists, each in declaration (or first-seen) order, and Lines, one line per entry, so a test can
// pin a machine's gaps with one ShouldBe. A complete report has five empty lists. The report covers
// the steps that were observed: it says nothing about histories no trace ran.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// What observed traces left unexercised in a machine's declaration, and which observed steps no
/// declaration explains.
/// </summary>
public sealed class TraceCoverageReport
{
  internal TraceCoverageReport
  (
    string machineName,
    int stepCount,
    int declaredTransitionCount,
    int declaredRefusalCount,
    IReadOnlyList<Transition> unexercisedTransitions,
    IReadOnlyList<Transition> unprovenTransitions,
    IReadOnlyList<DeclaredRefusal> unexercisedRefusals,
    IReadOnlyList<TraceCoverageStep> unmatchedSteps,
    IReadOnlyList<TraceCoverageStep> ambiguousSteps,
    Func<Transition, string> describe
  )
  {
    MachineName = machineName;
    StepCount = stepCount;
    DeclaredTransitionCount = declaredTransitionCount;
    DeclaredRefusalCount = declaredRefusalCount;
    UnexercisedTransitions = unexercisedTransitions;
    UnprovenTransitions = unprovenTransitions;
    UnexercisedRefusals = unexercisedRefusals;
    UnmatchedSteps = unmatchedSteps;
    AmbiguousSteps = ambiguousSteps;
    List<string> lines = [];
    foreach (Transition transition in unexercisedTransitions)
    {
      lines.Add($"transition not exercised: {describe(transition)}");
    }

    foreach (Transition transition in unprovenTransitions)
    {
      lines.Add($"transition not proven: {describe(transition)}");
    }

    foreach (DeclaredRefusal refusal in unexercisedRefusals)
    {
      lines.Add($"refusal not exercised: {refusal}");
    }

    foreach (TraceCoverageStep step in unmatchedSteps)
    {
      lines.Add($"step matches no declaration: {step.Description}");
    }

    foreach (TraceCoverageStep step in ambiguousSteps)
    {
      lines.Add($"step is ambiguous: {step.Description}");
    }

    Lines = lines;
  }

  /// <summary>
  /// Gets the machine name.
  /// </summary>
  public string MachineName { get; }

  /// <summary>
  /// Gets the number of observed steps.
  /// </summary>
  public int StepCount { get; }

  /// <summary>
  /// Gets the number of declared transitions (every transition except a region's initial transition).
  /// </summary>
  public int DeclaredTransitionCount { get; }

  /// <summary>
  /// Gets the number of declared refusals.
  /// </summary>
  public int DeclaredRefusalCount { get; }

  /// <summary>
  /// Gets the declared transitions no observed step took, in declaration order.
  /// </summary>
  public IReadOnlyList<Transition> UnexercisedTransitions { get; }

  /// <summary>
  /// Gets the declared transitions that some explanation of an observed step uses but no step proves: the
  /// step could also have run another branch to the same configuration (a guarded completion, for example).
  /// </summary>
  public IReadOnlyList<Transition> UnprovenTransitions { get; }

  /// <summary>
  /// Gets the declared refusals no observed step used, in declaration order.
  /// </summary>
  public IReadOnlyList<DeclaredRefusal> UnexercisedRefusals { get; }

  /// <summary>
  /// Gets the observed steps no declaration explains: ignored signals, and taken or refused steps the
  /// declaration cannot account for.
  /// </summary>
  public IReadOnlyList<TraceCoverageStep> UnmatchedSteps { get; }

  /// <summary>
  /// Gets the observed steps that more than one declared transition explains, so none of them is counted
  /// as exercised.
  /// </summary>
  public IReadOnlyList<TraceCoverageStep> AmbiguousSteps { get; }

  /// <summary>
  /// Gets a value indicating whether every declaration was proven exercised and every step was explained once.
  /// </summary>
  public bool IsComplete =>
    UnexercisedTransitions.Count == 0
    && UnprovenTransitions.Count == 0
    && UnexercisedRefusals.Count == 0
    && UnmatchedSteps.Count == 0
    && AmbiguousSteps.Count == 0;

  /// <summary>
  /// Gets one line per entry of the five lists, in that order.
  /// </summary>
  public IReadOnlyList<string> Lines { get; }

  /// <summary>
  /// Returns <see cref="Lines"/>, one per line, after a summary line.
  /// </summary>
  /// <returns>The report as text.</returns>
  public override string ToString() =>
    $"{MachineName}: {StepCount} steps, {DeclaredTransitionCount} transitions, {DeclaredRefusalCount} refusals{Environment.NewLine}" +
    string.Join(Environment.NewLine, Lines);
}
