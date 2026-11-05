#region Purpose
// What a caller can choose when a Ramani machine is drawn: the text of guards and behaviors, the title and
// the direction.
#endregion
#region Design
// The run-time model (StateMachineDefinition) holds guards and behaviors as delegates, not as source text,
// and reading a delegate's method name would need reflection (not AOT-safe, and a lambda's name is
// compiler noise). So the text is the caller's: DescribeBehavior maps a delegate to its label, and a
// delegate it does not know (null) is drawn as an ellipsis. A method group compares equal to a new
// delegate over the same method (Delegate.Equals), so a dictionary keyed by `(Func<Ctx, Sig, bool>)Guards.X`
// works as a lookup. The generator's Mermaid constant (063-001) has the source text; a generated label
// table that feeds this lookup is a follow-up (task 064-009 Results).
#endregion

namespace TimeWarp.Ramani.Pele;

/// <summary>
/// Options for drawing a Ramani machine with <see cref="RamaniStateDiagram"/>.
/// </summary>
public sealed class RamaniDiagramOptions
{
  /// <summary>
  /// Gets the label of a guard, an effect, an entry, exit or do behavior, or an invariant condition. Return
  /// null for a delegate without a label; it is drawn as <c>…</c>. Null draws every one as <c>…</c>.
  /// </summary>
  public Func<Delegate, string?>? DescribeBehavior { get; init; }

  /// <summary>
  /// Gets a value indicating whether the machine name is drawn as the diagram title. Defaults to true.
  /// </summary>
  public bool ShowTitle { get; init; } = true;

  /// <summary>
  /// Gets the direction the top level runs in: <c>TB</c>, <c>BT</c>, <c>LR</c> or <c>RL</c>. Null keeps Pele's
  /// default (top to bottom).
  /// </summary>
  public string? Direction { get; init; }
}
