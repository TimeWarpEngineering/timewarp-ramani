#region Purpose
// The interactions the sequence page can draw.
#endregion
#region Design
// PostingFlow and OperatorCoverage are the conformance interactions under the interaction tests,
// compiled from that source so the page cannot drift from them. The list is fixed. The page does
// not discover interactions by reflection.
//
// DemoInteraction:
// One interaction the sequence page can draw.
//
// Name:
// Gets the name shown in the list.
//
// Build:
// Gets the builder for this interaction's definition.
//
// DemoInteractions:
// The interactions the sequence page lists.
//
// All:
// Gets the interactions in list order.
#endregion

using TimeWarp.Ramani.Interactions;

namespace RamaniBlazorDemo;

public sealed class DemoInteraction
{
  public required string Name { get; init; }

  public required Func<InteractionDefinition> Build { get; init; }
}

public static class DemoInteractions
{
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
