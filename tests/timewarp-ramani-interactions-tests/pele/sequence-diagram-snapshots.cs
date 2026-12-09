#region Purpose
// Snapshots of the sequence diagrams PeleRenderer.RenderSequence draws for the posting flow and the operator example.
#endregion
#region Design
// Posting covers a typed lifeline, a call, a reply, an alt with two replies to one call, and a note.
// Coverage adds create, delete, found and lost ends, a gate, and the combined-fragment operators.
// Both are drawn with the default options (title, Arial).
#endregion

using TimeWarp.Ramani.Interactions;
using TimeWarp.Ramani.Interactions.Examples;
using TimeWarp.Ramani.Interactions.Pele;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Pele")]
public class SequenceDiagramSnapshots_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SequenceDiagramSnapshots_Given_>();

  public static async Task Posting_Should_MatchTheSnapshots()
  {
    InteractionDefinition interactionDefinition = PostingFlow.Definition();
    await SequenceSnapshots.Match(SequenceSnapshots.Dump(RamaniSequenceDiagram.ToSequenceDb(interactionDefinition)), "posting-flow.model", "txt");
    string svg = RamaniSequenceDiagram.Render(interactionDefinition).Svg;
    svg.ShouldContain("Post");
    svg.ShouldContain("pele-frame-alt");
    svg.ShouldContain("pele-activation");
    await SequenceSnapshots.Match(svg + "\n", "posting-flow", "svg");
  }

  public static async Task Coverage_Should_MatchTheSnapshots()
  {
    InteractionDefinition interactionDefinition = OperatorCoverage.Definition();
    await SequenceSnapshots.Match(SequenceSnapshots.Dump(RamaniSequenceDiagram.ToSequenceDb(interactionDefinition)), "operator-coverage.model", "txt");
    string svg = RamaniSequenceDiagram.Render(interactionDefinition).Svg;
    svg.ShouldContain("pele-frame-loop");
    svg.ShouldContain("pele-frame-par");
    svg.ShouldContain("ref Check");
    svg.ShouldContain("pele-destroy");
    await SequenceSnapshots.Match(svg + "\n", "operator-coverage", "svg");
  }
}
