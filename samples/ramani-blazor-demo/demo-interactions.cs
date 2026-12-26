#region Purpose
// The interactions the sequence page can draw.
#endregion
#region Design
// PostingFlow and OperatorCoverage are the conformance interactions under the interaction tests,
// compiled from that source so the page cannot drift from them. The list is fixed. The page does
// not discover interactions by reflection.
//
// DemoInteractions:
// The interactions the sequence page lists.
//
// All:
// Gets the interactions in list order.
#endregion

using TimeWarp.Ramani.Interactions;

namespace RamaniBlazorDemo;

public static class DemoInteractions
{
  public static IReadOnlyList<DemoExample<InteractionDefinition>> All { get; } =
  [
    new("PostJournalEntry", PostingFlow.Definition),
    new("Coverage", OperatorCoverage.Definition),
  ];
}
