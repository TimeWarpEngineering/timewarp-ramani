#region Purpose
// Lists unexercised declarations in declaration order and unmatched steps in first-seen order.
#endregion
#region Design
// Lines gives one description per gap for trace assertions. A complete report covers only
// the observed traces and makes no claim about other histories.
#endregion

namespace TimeWarp.Ramani;

public sealed class TraceCoverageReport
{
  internal TraceCoverageReport
  (
    string machineName,
    int stepCount,
    int declaredTransitionCount,
    int declaredRefusalCount,
    IReadOnlyList<Transition> unexercisedTransitions,
    IReadOnlyList<DeclaredRefusal> unexercisedRefusals,
    IReadOnlyList<TraceCoverageStep> unmatchedSteps,
    Func<Transition, string> describe
  )
  {
    MachineName = machineName;
    StepCount = stepCount;
    DeclaredTransitionCount = declaredTransitionCount;
    DeclaredRefusalCount = declaredRefusalCount;
    UnexercisedTransitions = unexercisedTransitions;
    UnexercisedRefusals = unexercisedRefusals;
    UnmatchedSteps = unmatchedSteps;
    List<string> lines = [];
    foreach (Transition transition in unexercisedTransitions)
    {
      lines.Add($"transition not exercised: {describe(transition)}");
    }

    foreach (DeclaredRefusal declaredRefusal in unexercisedRefusals)
    {
      lines.Add($"refusal not exercised: {declaredRefusal}");
    }

    foreach (TraceCoverageStep traceCoverageStep in unmatchedSteps)
    {
      lines.Add($"step matches no declaration: {traceCoverageStep.Description}");
    }

    Lines = lines;
  }

  public string MachineName { get; }

  public int StepCount { get; }

  public int DeclaredTransitionCount { get; }

  public int DeclaredRefusalCount { get; }

  public IReadOnlyList<Transition> UnexercisedTransitions { get; }

  public IReadOnlyList<DeclaredRefusal> UnexercisedRefusals { get; }

  public IReadOnlyList<TraceCoverageStep> UnmatchedSteps { get; }

  public bool IsComplete =>
    UnexercisedTransitions.Count == 0
    && UnexercisedRefusals.Count == 0
    && UnmatchedSteps.Count == 0;

  public IReadOnlyList<string> Lines { get; }

  public override string ToString() =>
    $"{MachineName}: {StepCount} steps, {DeclaredTransitionCount} transitions, {DeclaredRefusalCount} refusals{Environment.NewLine}" +
    string.Join(Environment.NewLine, Lines);
}
