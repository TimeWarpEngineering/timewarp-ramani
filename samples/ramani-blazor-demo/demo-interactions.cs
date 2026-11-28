#region Purpose
// The interactions the sequence page can draw.
#endregion
#region Design
// PostingFlow and OperatorCoverage are the conformance interactions under the interaction tests,
// compiled from that source so the page cannot drift from them. The list is fixed. The page does
// not discover interactions by reflection.
#endregion

using TimeWarp.Ramani.Interactions;

namespace RamaniBlazorDemo;

/// <summary>One interaction the sequence page can draw.</summary>
public sealed class DemoInteraction
{
  /// <summary>Gets the name shown in the list.</summary>
  public required string Name { get; init; }

  /// <summary>Gets the builder for this interaction's definition.</summary>
  public required Func<InteractionDefinition> Build { get; init; }
}

/// <summary>The interactions the sequence page lists.</summary>
public static class DemoInteractions
{
  /// <summary>Gets the interactions in list order.</summary>
  public static IReadOnlyList<DemoInteraction> All { get; } =
  [
    Entry("PostJournalEntry", PostingFlow.Definition),
    Entry("Coverage", OperatorCoverage.Definition),
  ];

  private static DemoInteraction Entry(string name, Func<InteractionDefinition> build)
  {
    return new DemoInteraction
    {
      Name = name,
      Build = build,
    };
  }
}
