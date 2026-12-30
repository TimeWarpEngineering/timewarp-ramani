#region Purpose
// The one call a DevTools host makes to draw Ramani models in the Diagrams plugin.
#endregion
#region Design
// RFC 017 (timewarp-dev-tools) puts each domain's diagram provider in the domain's repository. A host adds the
// Diagrams plugin and then this provider:
//   webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddDiagrams().AddRamaniDiagrams());
// AddDiagramModelReader uses TryAddEnumerable, so calling this twice registers each reader once. Order does not
// matter: RamaniDiagramKinds.Order places the sidebar groups.
#endregion

namespace TimeWarp.Ramani.DevTools;

public static class RamaniDiagramsDevToolsBuilderExtensions
{
  public static IDevToolsBuilder AddRamaniDiagrams(this IDevToolsBuilder devToolsBuilder)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    devToolsBuilder.ServiceCollection
      .AddDiagramModelReader<RamaniStateMachineReader>()
      .AddDiagramModelReader<RamaniClassModelReader>()
      .AddDiagramModelReader<RamaniUseCaseModelReader>()
      .AddDiagramModelReader<RamaniInteractionReader>()
      .AddDiagramModelReader<RamaniObjectModelReader>()
      .AddDiagramModelReader<RamaniPackageModelReader>()
      .AddDiagramModelReader<RamaniModelViewReader>();
    return devToolsBuilder;
  }
}
