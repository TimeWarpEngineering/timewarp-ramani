#region Purpose
// AddRamaniDiagrams registers the seven Ramani readers, each with its own DiagramKind, once however often it is called.
#endregion
#region Design
// The kinds keep the slugs and titles the Diagrams plugin used before timewarp-dev-tools task 017, so entry ids stay
// stable, and sit at order 10 and up, after Muundo's observed package diagram (order 0). The builder is a test double:
// the DevTools shell's own builder is internal, and AddRamaniDiagrams only needs its ServiceCollection.
#endregion

namespace TimeWarp.Ramani.DevTools.Tests;

[TestTag("DevTools")]
public class ProviderRegistration_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ProviderRegistration_Given_>();

  public static async Task AddRamaniDiagramsTwice_Should_RegisterEachReaderOnce()
  {
    ServiceCollection serviceCollection = new();
    TestDevToolsBuilder testDevToolsBuilder = new(serviceCollection);

    testDevToolsBuilder.AddRamaniDiagrams().ShouldBeSameAs(testDevToolsBuilder);
    testDevToolsBuilder.AddRamaniDiagrams();

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    IDiagramModelReader[] diagramModelReaders = [.. serviceProvider.GetServices<IDiagramModelReader>()];
    diagramModelReaders.Length.ShouldBe(7);
    diagramModelReaders.Select(static diagramModelReader => diagramModelReader.Marker)
      .ShouldBe(["Machine.Named", "ClassModel.Named", "UseCaseModel.Named", "Interaction.Named", "ObjectModel.Of", "PackageModel.Named", "Model.Named"], ignoreOrder: true);
    await Task.CompletedTask;
  }

  public static async Task Kinds_Should_KeepTheOldSlugsAndTitlesAfterOrderZero()
  {
    DiagramKind[] diagramKinds =
    [
      RamaniDiagramKinds.StateMachineDiagramKind,
      RamaniDiagramKinds.ClassModelDiagramKind,
      RamaniDiagramKinds.UseCaseDiagramKind,
      RamaniDiagramKinds.InteractionDiagramKind,
      RamaniDiagramKinds.ObjectModelDiagramKind,
      RamaniDiagramKinds.DeclaredPackageDiagramKind,
      RamaniDiagramKinds.ModelViewDiagramKind,
    ];

    diagramKinds.Select(static diagramKind => diagramKind.Slug)
      .ShouldBe(["state-machine", "class-model", "use-case", "interaction", "object-model", "declared-package", "model-view"]);
    RamaniDiagramKinds.StateMachineDiagramKind.Title.ShouldBe("State Machines");
    RamaniDiagramKinds.ClassModelDiagramKind.Title.ShouldBe("Class Models");
    diagramKinds.ShouldAllBe(static diagramKind => diagramKind.Order >= 10);
    diagramKinds.Select(static diagramKind => diagramKind.Order).ShouldBeUnique();
    await Task.CompletedTask;
  }

  private sealed class TestDevToolsBuilder(IServiceCollection serviceCollection) : IDevToolsBuilder
  {
    public IServiceCollection ServiceCollection { get; } = serviceCollection;

    public IDevToolsBuilder AddPlugin(DevToolsPlugin devToolsPlugin) => this;
  }
}
